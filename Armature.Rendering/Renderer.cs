using Armature.Core;
using Armature.Rendering.Passes;
using Armature.Vulkan;
using Brutal.GlfwApi;
using Brutal.Numerics;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;
using CommunityToolkit.HighPerformance;

namespace Armature.Rendering;

public sealed class Renderer : IDisposable
{
    private static readonly VkSampleCountFlags[] SampleCounts =
    [
        VkSampleCountFlags._64Bit, VkSampleCountFlags._32Bit,
        VkSampleCountFlags._16Bit, VkSampleCountFlags._8Bit, VkSampleCountFlags._4Bit,
        VkSampleCountFlags._2Bit
    ];

    private readonly VulkanContext _context;
    private readonly GlfwWindow _window;
    private readonly CoreDescriptors _coreDescriptors;
    private readonly SimulationTime _time;

    private readonly FrameResources[] _frameResources = new FrameResources[RenderConstants.MaxFramesInFlight];
    public RenderTargets Targets { get; private set; }

    public Swapchain Swapchain { get; }

    private bool _isFramebufferResized;
    private int _frameIndex;

    private readonly List<(int Order, IRenderPass Pass)>[] _passes =
        new List<(int, IRenderPass)>[Enum.GetValues<RenderPhase>().Length];

    private readonly List<IFrameListener> _listeners = [];

    public VkSampleCountFlags MsaaSamples { get; }

    public Renderer(VulkanContext context, GlfwWindow window, CoreDescriptors coreDescriptors, SimulationTime time)
    {
        _context = context;
        _window = window;
        _coreDescriptors = coreDescriptors;
        _time = time;

        for (var i = 0; i < _passes.Length; i++)
        {
            _passes[i] = [];
        }

        window.OnFramebufferSize += OnFramebufferResize;

        MsaaSamples = (VkSampleCountFlags)int.Min(RenderConstants.DefaultMsaa, (int)GetMaxSampleCount());

        for (var i = 0; i < RenderConstants.MaxFramesInFlight; i++)
        {
            _frameResources[i] = new FrameResources
            {
                ImageAvailable = _context.Device.CreateSemaphore(new VkSemaphoreCreateInfo(), null),
                Fence = _context.Device.CreateFence(VkFenceCreateFlags.SignaledBit, null),
                CommandBuffer = _context.Device.AllocateCommandBuffer(
                    new VkCommandBufferAllocateInfo
                    {
                        CommandPool = _context.CommandPool,
                        Level = VkCommandBufferLevel.Primary
                    }
                )
            };
        }

        Swapchain = new Swapchain(_context, _window);
        Targets = new RenderTargets(context.Allocator, Swapchain.SurfaceFormat.Format, Swapchain.Extent, MsaaSamples);
        RegisterCoreTargets();
    }

    private void RegisterCoreTargets()
    {
        _coreDescriptors.RegisterTarget(Targets.ResolvedColor, 0);
        _coreDescriptors.RegisterTarget(Targets.ResolvedDepth, 1);
        _coreDescriptors.RegisterTarget(Targets.PostProcessA, 2);
        _coreDescriptors.RegisterTarget(Targets.PostProcessB, 3);
    }

    public void AddPass(RenderPhase phase, IRenderPass pass, int order = 0)
    {
        var list = _passes[(int)phase];
        var entry = (order, pass);

        var i = list.Count;
        while (i > 0 && list[i - 1].Order > order) i--;
        list.Insert(i, entry);
    }

    public bool HasPass(Type type, RenderPhase renderPhase)
    {
        foreach (var phase in _passes)
        foreach (var pass in phase)
            if (pass.Pass.GetType() == type)
                return true;

        return false;
    }

    public void TryRemovePass(Type type)
    {
        for (var i = _passes.Length - 1; i >= 0; i--)
        {
            for (var j = 0; j < _passes[i].Count; j++)
            {
                if (_passes[i][j].Pass.GetType() == type)
                {
                    _passes[i].RemoveAt(i);
                }
            }
        }
    }

    public void AddListener(IFrameListener l) => _listeners.Add(l);

    private void RecreateSwapchain()
    {
        var size = _window.FramebufferSize;
        while ((size.X == 0 || size.Y == 0) && !_window.ShouldClose)
        {
            size = _window.FramebufferSize;
            Glfw.WaitEvents();
        }

        if (_window.ShouldClose)
            return;

        _context.Device.WaitIdle();

        Swapchain.Recreate(_window);

        Targets.Dispose();
        Targets = new RenderTargets(_context.Allocator, Swapchain.SurfaceFormat.Format, Swapchain.Extent, MsaaSamples);
        RegisterCoreTargets();

        foreach (var l in _listeners) l.OnResize(Targets);
    }

    private VkSampleCountFlags GetMaxSampleCount()
    {
        var p = _context.PhysicalDevice.GetProperties();
        var counts = p.Limits.FramebufferColorSampleCounts & p.Limits.FramebufferDepthSampleCounts;

        foreach (var c in SampleCounts)
        {
            if ((int)(counts & c) != 0) return c;
        }

        return VkSampleCountFlags._1Bit;
    }

    public void DrawFrame(ReadOnlySpan<RenderItem> items, float4x4 viewProj)
    {
        if (!BeginFrame(out var imageIndex, out var isSuboptimal)) return;
        RecordFrame(imageIndex, items, viewProj);
        SubmitFrame(imageIndex);
        PresentFrame(imageIndex, isSuboptimal);

        _frameIndex = (_frameIndex + 1) % RenderConstants.MaxFramesInFlight;
        _time.IncrementFrame();
    }

    private bool BeginFrame(out int imageIndex, out bool isSuboptimal)
    {
        _context.Device.WaitForFence(_frameResources[_frameIndex].Fence, -1);

        foreach (var l in _listeners) l.OnFrameBegin(_frameIndex);

        var result = _context.Device.AcquireNextImageKHR(Swapchain.Handle, -1,
            _frameResources[_frameIndex].ImageAvailable,
            VkFence.NullHandle,
            out imageIndex
        );

        if (result == VkResult.ErrorOutOfDateKHR)
        {
            RecreateSwapchain();
            isSuboptimal = false;
            return false;
        }

        isSuboptimal = (result == VkResult.SuboptimalKHR);

        if (result is not (VkResult.Success or VkResult.SuboptimalKHR))
            throw new InvalidOperationException($"Failed to acquire swapchain image: {result}");

        _frameResources[_frameIndex].CommandBuffer.Reset();

        return true;
    }

    private void RecordFrame(int imageIndex, ReadOnlySpan<RenderItem> items, float4x4 viewProj)
    {
        var r = _frameResources[_frameIndex];

        var context = new RenderContext
        {
            FrameResources = r,
            Targets = Targets,
            SwapchainImageView = Swapchain.ImageView(imageIndex),
            GlobalDescriptorSet = _coreDescriptors.GlobalSet,
            FrameIndex = _frameIndex,
            ViewProj = viewProj
        };
        context.BeginFrame();

        r.CommandBuffer.Begin(VkCommandBufferUsageFlags.OneTimeSubmitBit);

        ImageUtility.TransitionImage(
            Swapchain.Image(imageIndex),
            VkImageLayout.Undefined,
            VkImageLayout.ColorAttachmentOptimal,
            VkPipelineStageFlags.ColorAttachmentOutputBit,
            VkPipelineStageFlags.ColorAttachmentOutputBit,
            VkAccessFlags.None,
            VkAccessFlags.ColorAttachmentWriteBit,
            VkImageAspectFlags.ColorBit,
            r.CommandBuffer
        );

        foreach (var l in _listeners) l.OnPrepare(context);

        RunPhase(RenderPhase.PreScene, context, items);
        BeginScene(context);
        RunPhase(RenderPhase.Scene, context, items);
        ResolveScene(context);
        RunPhase(RenderPhase.PostScene, context, items);
        RunPhase(RenderPhase.Overlay, context, items);
        RunPhase(RenderPhase.Present, context, items);

        foreach (var l in _listeners) l.OnPostRecord(context);

        ImageUtility.TransitionImage(
            Swapchain.Image(imageIndex),
            VkImageLayout.ColorAttachmentOptimal,
            VkImageLayout.PresentSrcKHR,
            VkPipelineStageFlags.ColorAttachmentOutputBit,
            VkPipelineStageFlags.BottomOfPipeBit,
            VkAccessFlags.ColorAttachmentWriteBit,
            VkAccessFlags.None,
            VkImageAspectFlags.ColorBit,
            r.CommandBuffer
        );

        r.CommandBuffer.End();
    }

    private void RunPhase(RenderPhase phase, RenderContext ctx, ReadOnlySpan<RenderItem> items)
    {
        foreach (var (_, pass) in _passes[(int)phase].AsSpan())
        {
            pass.Record(ctx, items);
        }
    }

    private unsafe void BeginScene(RenderContext ctx)
    {
        var colorAttachment = ctx.Targets.Color.AsColorAttachment(ctx.CommandBuffer);
        var depthAttachment = ctx.Targets.Depth.AsDepthAttachment(ctx.CommandBuffer);

        ctx.CommandBuffer.BeginRendering(
            new VkRenderingInfo
            {
                RenderArea = new VkRect2D(ctx.Targets.Extent),
                LayerCount = 1,
                ColorAttachmentCount = 1,
                ColorAttachments = &colorAttachment,
                DepthAttachment = &depthAttachment
            }
        );
        ctx.CommandBuffer.EndRendering();
        
        ctx.SetSceneColor(ctx.Targets.Color);
    }

    private unsafe void ResolveScene(RenderContext ctx)
    {
        var colorAttachment = ctx.Targets.Color.AsColorAttachment(ctx.CommandBuffer, resolve: ctx.Targets.ResolvedColor,
            overwritesAll: true);
        var depthAttachment = ctx.Targets.Depth.AsDepthAttachment(ctx.CommandBuffer, resolve: ctx.Targets.ResolvedDepth,
            overwritesAll: true);

        ctx.CommandBuffer.BeginRendering(
            new VkRenderingInfo
            {
                RenderArea = new VkRect2D(ctx.Targets.Extent),
                LayerCount = 1,
                ColorAttachmentCount = 1,
                ColorAttachments = &colorAttachment,
                DepthAttachment = &depthAttachment
            }
        );
        ctx.CommandBuffer.EndRendering();
        
        ctx.SetSceneColor(ctx.Targets.ResolvedColor);
    }

    private void SubmitFrame(int imageIndex)
    {
        var r = _frameResources[_frameIndex];

        _context.Device.ResetFences([r.Fence]);

        _context.Queue.Submit(
            [r.ImageAvailable],
            [VkPipelineStageFlags.ColorAttachmentOutputBit],
            [r.CommandBuffer],
            [Swapchain.RenderFinished(imageIndex)],
            r.Fence
        );
    }

    private unsafe void PresentFrame(int imageIndex, bool isSuboptimal)
    {
        var swapchain = Swapchain.Handle;
        var signalSemaphore = Swapchain.RenderFinished(imageIndex);

        var result = _context.Queue.PresentKHR(
            new VkPresentInfoKHR
            {
                WaitSemaphoreCount = 1,
                WaitSemaphores = &signalSemaphore,
                SwapchainCount = 1,
                Swapchains = &swapchain,
                ImageIndices = &imageIndex
            }
        );

        if (result is not (VkResult.Success or VkResult.SuboptimalKHR or VkResult.ErrorOutOfDateKHR))
            throw new InvalidOperationException($"Failed to present swapchain image: {result}");

        if (_isFramebufferResized || isSuboptimal || result is VkResult.ErrorOutOfDateKHR or VkResult.SuboptimalKHR)
        {
            _isFramebufferResized = false;
            RecreateSwapchain();
        }
    }

    private void OnFramebufferResize(GlfwWindow window, int2 size)
    {
        _isFramebufferResized = true;
    }

    public void Dispose()
    {
        _window.OnFramebufferSize -= OnFramebufferResize;

        foreach (var r in _frameResources)
        {
            r.DestroySync(_context.Device);
        }

        Targets.Dispose();
        Swapchain.Dispose();
    }
}