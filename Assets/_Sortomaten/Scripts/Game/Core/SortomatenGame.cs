using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Flow;
using Sortomaten.Views;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Sortomaten
{
    /// <summary>
    /// Roden: sætter kamera, input, lærred og lyd op og bygger hele demoen i kode.
    /// Lokal demotilstand: storskærmen øverst og én station nederst på samme skærm.
    /// </summary>
    public sealed class SortomatenGame : MonoBehaviour
    {
        public static SortomatenGame Instance { get; private set; }

        public Canvas Canvas { get; private set; }
        public PixelCanvasScaler Scaler { get; private set; }
        public RectTransform Root { get; private set; }
        public ShiftDirector Director { get; private set; }

        RectTransform world;
        Fx fx;
        BigScreenView big;
        StationView station;
        TitleOverlay title;
        PhaseBanner banner;
        EndOverlay end;
        OperatorPanel op;
        HintView hint;
        RotateOverlay rotate;

        void Awake()
        {
            Instance = this;
            Tween.Host = this;
            Application.targetFrameRate = 60;

            SetupCamera();
            SetupEventSystem();
            SetupCanvas();
            Sfx.Create(transform);
            Build();
            Layout(Scaler.LogicalSize);
            Scaler.Resized += Layout;
        }

        void Start() => Director.StartShift();

        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = (Color)Palette.Ink;
        }

        static void SetupEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        void SetupCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.pixelPerfect = true;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();
            Scaler = go.AddComponent<PixelCanvasScaler>();
            Root = Ui.Rect("Root", go.transform);
        }

        void Build()
        {
            world = Ui.Rect("Anlæg", Root);
            station = StationView.Create(world);
            big = BigScreenView.Create(world);
            fx = Fx.Create(Root, world);
            hint = HintView.Create(Root);
            end = EndOverlay.Create(Root);
            banner = PhaseBanner.Create(Root);
            title = TitleOverlay.Create(Root);
            op = OperatorPanel.Create(Root);
            rotate = RotateOverlay.Create(Root);

            Director = gameObject.AddComponent<ShiftDirector>();
            Director.Init(station, big, title, banner, end, op, hint);
        }

        void Layout(Vector2 size)
        {
            Root.Place(0, 0, size.x, size.y);
            world.Place(0, 0, size.x, size.y);
            float topH = Mathf.Round(Mathf.Clamp(size.y * 0.4f, 108f, 170f));
            float stationH = size.y - topH;
            station.Layout(new Vector2(size.x, stationH));
            big.Layout(0, stationH, size.x, topH);
            fx.Layout(size);
            hint.Layout(size);
            end.Layout(new Rect(0, 0, size.x, stationH));
            banner.Layout(size);
            title.Layout(size);
            op.Layout(size);
            rotate.Layout(size);
        }
    }
}
