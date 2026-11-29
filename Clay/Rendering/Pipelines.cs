using Armature.Rendering;
using Armature.Rendering.Pipelines;
using Brutal;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Clay.Rendering;

public static class Pipelines
{
    public static void Register(GraphicsBackend graphics)
    {
        ShaderLibrary.AddRoot(Path.Combine(AppContext.BaseDirectory, "shaders"));
        
        var b = new MeshPipelineBuilder(graphics.Context.Device, graphics.Pipelines);
        DescriptorSetLayoutEx[] layouts = [graphics.CoreDescriptors.GlobalLayout, graphics.CoreDescriptors.PerFrameLayout];
        
        b.Add("Planet Color", "planet.vert", "planet.frag", new MeshPipelineOptions
        {
            ColorFormat = graphics.SwapchainFormat,
            Samples = graphics.Renderer.MsaaSamples,
            PolygonMode = VkPolygonMode.Fill,
            FragmentPushSize = ByteSize.Of<PushConstantBlocks.PlanetBlock>(),
            Layouts = layouts,
            CullMode = VkCullModeFlags.None
        });    
        b.Add("Planet Wireframe", "planet.vert", "planet.frag", new MeshPipelineOptions
        {
            ColorFormat = graphics.SwapchainFormat,
            Samples = graphics.Renderer.MsaaSamples,
            PolygonMode = VkPolygonMode.Line,
            FragmentPushSize = ByteSize.Of<PushConstantBlocks.PlanetBlock>(),
            Layouts = layouts,
            CullMode = VkCullModeFlags.None
        });    
    }
}