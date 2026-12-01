using Armature.Editor.Passes;
using Armature.Rendering;
using Armature.Rendering.Pipelines;
using Brutal;
using Brutal.VulkanApi;

namespace Armature.Editor;

public static class EditorPipelines
{
    public static void Register(GraphicsBackend graphics, EditorDescriptors editor)
    {
        ShaderLibrary.AddRoot(Path.Combine(AppContext.BaseDirectory, "shaders", "editor"));

        var m = new MeshPipelineBuilder(graphics.Context.Device, graphics.Pipelines);
        var c = new ComputePipelineBuilder(graphics.Context.Device, graphics.Pipelines);

        m.Add("Selection Mask", "world_space.vert", "selection_mask.frag", new MeshPipelineOptions
        {
            ColorFormat = VkFormat.R8UNorm,
            FragmentPushSize = ByteSize.Of<PushConstantBlocks.TextureFragmentBlock>(),
            Layouts = [graphics.CoreDescriptors.GlobalLayout, graphics.CoreDescriptors.PerFrameLayout]
        });

        m.Add("Entity Id", "world_space.vert", "entity_id.frag", new MeshPipelineOptions
        {
            ColorFormat = VkFormat.R32UInt,
            FragmentPushSize = ByteSize.Of<PushConstantBlocks.EntityIdBlock>()
        });
        
        m.Add("Outline Composite", "fullscreen.vert", "outline_composite.frag", new MeshPipelineOptions
        {
            ColorFormat = graphics.SwapchainFormat,
            FragmentPushSize = ByteSize.Of<int>() * 2,
            Layouts = [graphics.CoreDescriptors.GlobalLayout]
        });
        
        m.Add("Viewport Capture", "fullscreen.vert", "viewport_capture.frag", new MeshPipelineOptions
        {
            ColorFormat = graphics.SwapchainFormat,
            FragmentPushSize = ByteSize.Of<ViewportCapturePass.PushData>(),
            Layouts = [graphics.CoreDescriptors.GlobalLayout]
        });
        
        m.Add("Gizmo", "world_space.vert", "flat_color.frag", new MeshPipelineOptions
        {
            ColorFormat = graphics.SwapchainFormat,
            Samples = graphics.Renderer.MsaaSamples,
            FragmentPushSize = ByteSize.Of<PushConstantBlocks.ColorFragmentBlock>(),
            Layouts = [graphics.CoreDescriptors.GlobalLayout, graphics.CoreDescriptors.PerFrameLayout],
            PolygonMode = VkPolygonMode.Line
        });
        
        c.Add("Seed Init", "seed_init.comp", new ComputePipelineOptions
        {
            ComputePushSize = ByteSize.Zero,
            Layouts = [editor.SeedLayout]
        });
        
        c.Add("Jump Flood", "jump_flood.comp", new ComputePipelineOptions
        {
            ComputePushSize = ByteSize.Of<uint>(),
            Layouts = [editor.SeedLayout]
        });
    }
}