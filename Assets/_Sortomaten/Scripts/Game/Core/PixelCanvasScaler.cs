using System;
using UnityEngine;
using UnityEngine.UI;

namespace Sortomaten
{
    /// <summary>
    /// Skalerer lærredet i hele heltal, så pixelarten forbliver skarp. Det logiske lærred er mindst
    /// 480 × 270 og bliver højere på 4:3-skærme som iPad, hvor layoutet så får mere plads.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class PixelCanvasScaler : MonoBehaviour
    {
        public const int MinWidth = 480;
        public const int MinHeight = 270;

        CanvasScaler scaler;
        Vector2Int lastScreen;

        public int Scale { get; private set; } = 1;

        public Vector2 LogicalSize { get; private set; } = new Vector2(MinWidth, MinHeight);

        public event Action<Vector2> Resized;

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.referencePixelsPerUnit = 100f;
            Apply(true);
        }

        void Update() => Apply(false);

        void Apply(bool force)
        {
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (!force && screen == lastScreen)
                return;

            lastScreen = screen;
            float fit = Mathf.Min(screen.x / (float)MinWidth, screen.y / (float)MinHeight);
            Scale = Mathf.Max(1, fit >= 2f ? Mathf.FloorToInt(fit) : Mathf.FloorToInt(fit));
            if (fit < 1f)
                Scale = 1;
            scaler.scaleFactor = Scale;
            LogicalSize = new Vector2(Mathf.Floor(screen.x / (float)Scale), Mathf.Floor(screen.y / (float)Scale));
            Resized?.Invoke(LogicalSize);
        }
    }
}
