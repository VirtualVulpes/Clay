using System.Diagnostics;
using Armature.Core;
using Armature.DebugUi;
using Armature.Editor;
using Armature.Input;
using Armature.Rendering;
using Armature.Scene;
using Armature.Scene.Systems;
using Armature.SceneRendering;
using Brutal.GlfwApi;
using Brutal.Numerics;
using Clay.Debug;
using Clay.EditorEx;
using Clay.Rendering;
using Clay.Rendering.Passes;
using Clay.Scene;
using Clay.Scene.Systems;
using Clay.Scenes;
using CameraController = Clay.Rendering.CameraController;

namespace Clay;

public sealed class App : IDisposable
{
    private readonly GlfwWindow _window;
    private readonly SimulationTime _time;
    private readonly InputManager _input;
    private readonly GraphicsBackend _graphics;
    private readonly ViewportState _viewport = new();

    private readonly AssetLibrary _assets;

    private readonly SceneRenderer _sceneRenderer;

    private readonly ImGuiManager _imGui;

    private readonly World _world;
    private readonly SystemManager _systems;
    private readonly CameraSystem _camera;
    private readonly CameraController _cameraController;

    private readonly Editor _editor;

    private readonly CelestialDebug _celestialDebug;

    public App()
    {
        _window = Glfw.CreateWindow(new GlfwWindow.CreateInfo { Title = "Clay", Size = new int2(1280, 720) });
        _time = new SimulationTime();

        _input = new InputManager(_window);

        _graphics = new GraphicsBackend(_window, _time);

        _imGui = new ImGuiManager(_graphics, _window, _input);

        _assets = new AssetLibrary(_graphics, Path.Join(AppContext.BaseDirectory, "textures"),
            Path.Join(AppContext.BaseDirectory, "models"));
        _assets.LoadTextures("brick.ktx2", "statue.ktx2", "viking_room.ktx2");
        _assets.LoadModel("viking_room", "viking_room.gltf");

        _sceneRenderer = new SceneRenderer(_graphics, _assets.Meshes);

        _world = new World();

        _systems = new SystemManager();
        _systems.AddSystem(new RenderSystem(_world));
        _systems.AddSystem(new RotateSystem(_world));
        _camera = _systems.AddSystem(new CameraSystem(_world));
        var resolver = new AssetResolver(_assets, _graphics.Pipelines);
        var scene = CelestialScene.Create();
        new SceneLoader(resolver).Load(scene, _world);
        var frameEntities = new CelestialSceneLoader(resolver).Load(scene, _world);
        _cameraController = new CameraController(_input, _world, _camera, frameEntities);

        _editor = new Editor(_graphics, _assets.Meshes, _input, _world, _imGui, _viewport);
        InspectorEx.Register(_editor.Inspector);

        _celestialDebug = new CelestialDebug(_world, _camera);
        var bodySystem = _systems.AddSystem(new CelestialSystem(_world, _assets.Meshes));
        _systems.AddSystem(new FrameSystem(_world, _time));
        _systems.AddSystem(new FrameMembershipSystem(_world));
        var bodyRenderSystem =
            _systems.AddSystem(new CelestialRenderSystem(_world, bodySystem, _cameraController, _celestialDebug));
        Pipelines.Register(_graphics);
        _graphics.Renderer.AddPass(RenderPhase.Scene,
            new CelestialPass(bodyRenderSystem.Scene, _graphics.Pipelines.GetPipeline("Celestial Color"),
                _graphics.Pipelines.GetPipeline("Celestial Wireframe"), _assets.Meshes, _celestialDebug));
    }

    public void Run()
    {
        _input.SetInputMode(InputMode.CameraControl);

        _systems.Start();

        var last = Stopwatch.GetTimestamp();

        var renderSystem = _systems.GetSystem<RenderSystem>();
        var celestials = _systems.GetSystem<CelestialRenderSystem>();

        while (!_window.ShouldClose)
        {
            var now = Stopwatch.GetTimestamp();
            var deltaTime = float.Min((float)Stopwatch.GetElapsedTime(last, now).TotalSeconds, 0.1f);
            last = now;
            _time.Advance(deltaTime);

            _input.Update();

            Glfw.PollEvents();

            _systems.Update(deltaTime);
            _assets.Meshes.CollectGarbage(_time.FrameCount);

            if (_input.IsKeyPressed(GlfwKey.Escape) && !_input.IsUiCapturingKeyboard())
                _window.ShouldClose = true;

            _imGui.NewFrame(deltaTime);

            _editor.Update();
            _cameraController.Update(deltaTime);

            renderSystem.BuildScene(_camera.GetActiveCameraData(_viewport.IsValid ? _viewport.Size : _graphics.Size));
            _editor.OnSceneBuilt(renderSystem.Scene);

            celestials.BuildCelestialBodies(renderSystem.Scene.CameraOrigin, renderSystem.Scene.Frustum);
            
            _celestialDebug.Draw();
            SimulationTimeDebug.Draw(_time);

            _sceneRenderer.Submit(renderSystem.Scene);
            _graphics.Renderer.DrawFrame(_sceneRenderer.Items, _sceneRenderer.ViewProj);
        }
    }

    public void Dispose()
    {
        _graphics.WaitIdle();

        _editor.Dispose();
        _imGui.Dispose();
        _sceneRenderer.Dispose();
        _assets.Dispose();
        _input.Dispose();
        _graphics.Dispose();
        _window.Dispose();

        Glfw.Terminate();
    }
}