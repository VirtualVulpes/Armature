using Armature.Rendering;
using Armature.Rendering.Passes;
using Armature.Vulkan;
using Brutal;
using Brutal.Numerics;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Armature.Editor.Passes;

public class WidgetPass : IRenderPass
{
    private readonly Pipeline _pipeline;
    private readonly WidgetSceneData _scene;

    public WidgetPass(Pipeline pipeline, WidgetSceneData scene)
    {
        _pipeline = pipeline;
        _scene = scene;
    }

    public unsafe void Record(in RenderContext ctx, ReadOnlySpan<RenderItem> _)
    {
        
        var cmd = ctx.CommandBuffer;
        var t = ctx.Targets;

        var colorAttachment = ctx.SceneColor.AsColorAttachment(cmd);
        var depthAttachment = t.Depth.AsDepthAttachment(cmd);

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

        ctx.CommandBuffer.SetViewport(0, [
            new VkViewport
            {
                X = 0.0f,
                Y = ctx.Targets.Extent.Height,
                Width = ctx.Targets.Extent.Width,
                Height = -ctx.Targets.Extent.Height,
                MinDepth = 0.0f,
                MaxDepth = 1.0f
            }
        ]);
        ctx.CommandBuffer.SetScissor(0, [new VkRect2D(ctx.Targets.Extent)]);

        ctx.CommandBuffer.BindPipeline(VkPipelineBindPoint.Graphics, _pipeline.Handle);
        ctx.CommandBuffer
            .BindDescriptorSets(VkPipelineBindPoint.Graphics, _pipeline.Layout, 0,
                [ctx.GlobalDescriptorSet, ctx.PerFrameDescriptorSet],
                null);

        for (var i = 0; i < _scene.WidgetCount; i++)
        {
            var w = _scene.Widgets[i];

            var model = float4x4.CreateTranslation(w.Position);
            
            var vertPush = new PushConstantBlocks.VertexBlock
            {
                Mvp = model * ctx.ViewProj,
                Model = model
            };
            ctx.CommandBuffer.PushConstants(_pipeline.Layout, VkShaderStageFlags.VertexBit, ByteSize.Zero,
                vertPush);
            
            ctx.CommandBuffer.BindVertexBuffers(0, [w.Mesh.VertexBuffer], [new ByteSize64(0)]);
            ctx.CommandBuffer.BindIndexBuffer(w.Mesh.IndexBuffer, new ByteSize64(0), VkIndexType.UInt32);
            ctx.CommandBuffer.DrawIndexed(w.Mesh.IndexCount, 1, 0, 0, 0);
        }
        
        ctx.CommandBuffer.EndRendering();
    }
}