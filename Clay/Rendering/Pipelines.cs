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
        
        b.Add("Planet", "world_space.vert", "planet.frag", new MeshPipelineOptions
        {
            ColorFormat = graphics.SwapchainFormat,
            PolygonMode = VkPolygonMode.Line,
            FragmentPushSize = ByteSize.Zero,
            Layouts = layouts
        });    
    }
}