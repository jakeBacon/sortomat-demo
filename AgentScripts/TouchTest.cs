using System;
using System.Text;
using System.Threading.Tasks;
using Sortomaten;
using Sortomaten.Model;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// Agent-værktøj: tester rigtigt input i Play Mode med en virtuel touchskærm.
/// To fingre samtidig: den ene fejer metaldetektoren over tingen, den anden drejer lysscannerens knap.
/// Bagefter trækker én finger tingen ned i en skakt.
/// </summary>
public static class TouchTest
{
    static Touchscreen screen;
    static readonly StringBuilder log = new StringBuilder();

    static Vector2 ScreenOf(RectTransform rt, Vector2 offset = default)
    {
        var world = rt.TransformPoint(rt.rect.center);
        return RectTransformUtility.WorldToScreenPoint(null, world) + offset * SortomatenGame.Instance.Scaler.Scale;
    }

    static void Touch(int id, TouchPhase phase, Vector2 pos)
    {
        InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = pos, pressure = 1f });
    }

    static async Task Frames(int n)
    {
        int start = Time.frameCount;
        while (Time.frameCount < start + n)
            await Task.Delay(10);
    }

    static async Task Until(Func<bool> condition, float timeout)
    {
        float start = Time.realtimeSinceStartup;
        while (!condition())
        {
            if (Time.realtimeSinceStartup - start > timeout)
                throw new TimeoutException(SortomatenGame.Instance.Director.Describe());
            await Task.Delay(30);
        }
    }

    public static async Task<string> Run()
    {
        log.Clear();
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        screen = InputSystem.GetDevice<Touchscreen>() ?? InputSystem.AddDevice<Touchscreen>();

        var game = SortomatenGame.Instance;
        var d = game.Director;
        var station = (Sortomaten.Views.StationView)typeof(SortomatenGame)
            .GetField("station", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(game);

        d.StartShift();
        await Task.Delay(600);

        // Stempel ind med en finger.
        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Touch(1, TouchPhase.Began, center);
        await Frames(3);
        Touch(1, TouchPhase.Ended, center);
        log.AppendLine("Stemplet ind med tryk");

        await Until(() => d.WaitingForTeam, 30f);
        var item = station.Front;
        log.AppendLine("Første ting ankommet: " + item.Item.Id);

        // Finger 1 på stavens håndtag, finger 2 på knappen – samtidig.
        var wandHandle = ScreenOf(station.Detector.Wand, new Vector2(0f, -36f));
        var itemPos = ScreenOf(item.Rect, new Vector2(0f, -36f));
        var knob = ScreenOf(station.Scanner.KnobRect);
        float r = 14f * game.Scaler.Scale;
        Touch(1, TouchPhase.Began, wandHandle);
        Touch(2, TouchPhase.Began, knob + new Vector2(r, 0f));
        await Frames(3);

        float maxSignal = 0f;
        for (int i = 1; i <= 40; i++)
        {
            float t = i / 40f;
            Touch(1, TouchPhase.Moved, Vector2.Lerp(wandHandle, itemPos, Mathf.Min(1f, t * 1.6f)) + new Vector2(Mathf.Sin(t * 12f) * 6f * game.Scaler.Scale, 0f));
            float a = -t * Mathf.PI * 1.5f;
            Touch(2, TouchPhase.Moved, knob + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            await Frames(1);
            maxSignal = Mathf.Max(maxSignal, station.Detector.Signal);
            if (i == 30)
                ScreenCapture.CaptureScreenshot("Screenshots/t1_to_fingre.png");
        }

        log.AppendLine($"Metaldetektor: maks. signal {maxSignal:F2} (tingen er {(item.Item.IsMetal ? "metal" : "ikke metal")}), i brug={station.Detector.InUse}");
        log.AppendLine($"Lysscanner i brug samtidig: {station.Scanner.InUse}");
        Touch(1, TouchPhase.Ended, itemPos);
        Touch(2, TouchPhase.Ended, knob);
        await Frames(10);

        // Træk tingen ned i den rigtige skakt med én finger.
        var category = (Category)(int)item.Item.Material;
        var from = ScreenOf(item.Rect);
        var to = ScreenOf(station.ChuteFor(category).Rect);
        int indexBefore = d.Timeline.Index;
        Touch(3, TouchPhase.Began, from);
        await Frames(3);
        for (int i = 1; i <= 20; i++)
        {
            Touch(3, TouchPhase.Moved, Vector2.Lerp(from, to, i / 20f));
            await Frames(1);
        }

        Touch(3, TouchPhase.Ended, to);
        await Until(() => d.Timeline.Index > indexBefore || d.Timeline.History.Count > 0, 5f);
        var last = d.Timeline.History.Count > 0 ? d.Timeline.History[0] : default;
        log.AppendLine($"Træk til skakt: {item.Item.Id} → {last.Category} (rigtigt={last.IsCorrect}), indeks {indexBefore} → {d.Timeline.Index}");
        await Task.Delay(800);
        ScreenCapture.CaptureScreenshot("Screenshots/t2_efter_sortering.png");
        await Task.Delay(300);
        return log.ToString();
    }
}
