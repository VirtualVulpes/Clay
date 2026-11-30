using Armature.Rendering;
using Armature.Rendering.Meshes;
using Armature.Rendering.Passes;
using Armature.Vulkan;
using Brutal;
using Brutal.Numerics;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;
using Clay.Debug;

namespace Clay.Rendering.Passes;

public class CelestialPass : IRenderPass
{
    private readonly CelestialSceneData _scene;
    private readonly Pipeline _color;
    private readonly Pipeline _wireframe;
    private readonly MeshManager _meshes;
    private readonly CelestialDebug _debug;

    public CelestialPass(CelestialSceneData scene, Pipeline color, Pipeline wireframe, MeshManager meshes, CelestialDebug debug)
    {
        _scene = scene;
        _color = color;
        _wireframe = wireframe;
        _meshes = meshes;
        _debug = debug;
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

        var pipeline = _debug.IsWireframe ? _wireframe : _color;
        
        ctx.CommandBuffer.BindPipeline(VkPipelineBindPoint.Graphics, pipeline.Handle);
        ctx.CommandBuffer
            .BindDescriptorSets(VkPipelineBindPoint.Graphics, pipeline.Layout, 0,
                [ctx.GlobalDescriptorSet, ctx.PerFrameDescriptorSet],
                null);

        for (var b = 0; b < _scene.BodyCount; b++)
        {
            var body = _scene.Bodies[b];
            var rot = float4x4.CreateFromQuaternion(body.Rotation);

            for (var i = 0; i < body.ChunkCount; i++)
            {
                var chunk = _scene.Chunks[body.ChunkIndex + i];

                var model = rot;
                model.M41 = chunk.Position.X;
                model.M42 = chunk.Position.Y;
                model.M43 = chunk.Position.Z;

                var vertPush = new PushConstantBlocks.VertexBlock
                {
                    Mvp = model * ctx.ViewProj,
                    Model = model
                };
                ctx.CommandBuffer.PushConstants(pipeline.Layout, VkShaderStageFlags.VertexBit, ByteSize.Zero,
                    vertPush);

                var fragPush = new PushConstantBlocks.CelestialBlock
                {
                    Color = GetColor(chunk.Level),
                    LightDir = body.ToSun
                    
                };
                ctx.CommandBuffer.PushConstants(pipeline.Layout, VkShaderStageFlags.FragmentBit, ByteSize.Of<PushConstantBlocks.VertexBlock>(),
                    fragPush);
                
                var gpuMesh = _meshes.GetGpuMesh(chunk.MeshId);

                ctx.CommandBuffer.BindVertexBuffers(0, [gpuMesh.VertexBuffer], [new ByteSize64(0)]);
                ctx.CommandBuffer.BindIndexBuffer(gpuMesh.IndexBuffer, new ByteSize64(0), VkIndexType.UInt32);
                ctx.CommandBuffer.DrawIndexed(gpuMesh.IndexCount, 1, 0, 0, 0);
            }
        }

        ctx.CommandBuffer.EndRendering();
    }

    private float3 GetColor(uint level)
    {
        switch (level % 6)
        {
            case 0:
                return new float3(1.0f, 0.0f, 0.0f);
            case 1:
                return new float3(0.0f, 1.0f, 0.0f);
            case 2:
                return new float3(0.0f, 0.0f, 1.0f);
            case 3:
                return new float3(1.0f, 1.0f, 0.0f);
            case 4:
                return new float3(1.0f, 0.0f, 1.0f);
            case 5:
                return new float3(0.0f, 1.0f, 1.0f);
            default:
                return new float3(1.0f);
        }
    }
}