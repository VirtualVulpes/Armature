using Armature.Rendering;
using Armature.Rendering.Passes;
using Armature.Vulkan;
using Brutal;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Armature.Editor.Passes;

public class GizmoPass : IRenderPass
{
    private readonly Pipeline _pipeline;
    
    private readonly GizmoSceneData _scene = new();

    public GizmoPass(Pipeline pipeline)
    {
        _pipeline = pipeline;
    }

    public unsafe void Record(in RenderContext ctx, ReadOnlySpan<RenderItem> _)
    {
        Gizmos.Build(_scene);
        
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

        for (var i = 0; i < _scene.GizmoCount; i++)
        {
            var w = _scene.Gizmos[i];
            
            var vertPush = new PushConstantBlocks.VertexBlock
            {
                Mvp = w.Model * ctx.ViewProj,
                Model = w.Model
            };
            ctx.CommandBuffer.PushConstants(_pipeline.Layout, VkShaderStageFlags.VertexBit, ByteSize.Zero,
                vertPush);
            
            var fragPush = new PushConstantBlocks.ColorFragmentBlock
            {
                Color = w.Color
            };
            ctx.CommandBuffer.PushConstants(_pipeline.Layout, VkShaderStageFlags.FragmentBit,
                ByteSize.Of<PushConstantBlocks.VertexBlock>(), fragPush);
            
            ctx.CommandBuffer.BindVertexBuffers(0, [w.Mesh.VertexBuffer], [new ByteSize64(0)]);
            ctx.CommandBuffer.BindIndexBuffer(w.Mesh.IndexBuffer, new ByteSize64(0), VkIndexType.UInt32);
            ctx.CommandBuffer.DrawIndexed(w.Mesh.IndexCount, 1, 0, 0, 0);
        }
        
        ctx.CommandBuffer.EndRendering();
    }
}