using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Agent-værktøj: sætter Game-vinduet til en fast opløsning, så skærmbilleder er sammenlignelige.</summary>
public static class GameViewSize
{
    public static string Set(int width, int height)
    {
        var asm = typeof(Editor).Assembly;
        var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var instance = singleton.GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)GameViewSizeGroupType.Standalone });
        var groupType = group.GetType();

        var sizeType = asm.GetType("UnityEditor.GameViewSize");
        var sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
        string label = $"Sortomaten {width}x{height}";

        int total = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
        int index = -1;
        for (int i = 0; i < total; i++)
        {
            var s = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
            int w = (int)sizeType.GetProperty("width").GetValue(s);
            int h = (int)sizeType.GetProperty("height").GetValue(s);
            var kind = sizeType.GetProperty("sizeType").GetValue(s).ToString();
            if (w == width && h == height && kind == "FixedResolution")
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            var ctor = sizeType.GetConstructor(new[] { sizeKind, typeof(int), typeof(int), typeof(string) });
            var size = ctor.Invoke(new object[] { Enum.Parse(sizeKind, "FixedResolution"), width, height, label });
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
            index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
        }

        var gameViewType = asm.GetType("UnityEditor.GameView");
        var window = EditorWindow.GetWindow(gameViewType);
        var prop = gameViewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (prop != null)
            prop.SetValue(window, index);
        else
            gameViewType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Invoke(window, new object[] { index, null });

        window.Repaint();
        return $"Game view → {width}x{height} (index {index})";
    }
}
