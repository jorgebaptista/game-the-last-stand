using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Fresh Level2 shop in Play Mode: unity command script run --file Tests/TrapInfo.cs --entry TrapInfo.Run
public static class TrapInfo
{
    private static void Check(string actual, string expected, int lines = 2)
    {
        var parts = actual.Split('\n');
        if (actual != expected || parts.Length != lines || parts.Any(p => p.Length > (lines == 2 ? 32 : 38)))
            throw new InvalidOperationException($"Expected '{expected}', got '{actual}'");
    }

    private static float Read<T>(SerializedProperty entry, string field) where T : Component
    {
        var prefab = (GameObject)entry.FindPropertyRelative("prefab").objectReferenceValue;
        using var settings = new SerializedObject(prefab.GetComponent<T>());
        return settings.FindProperty(field).floatValue;
    }

    public static async Task<string> Run()
    {
        await Awaitable.NextFrameAsync();
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        var manager = Object.FindFirstObjectByType<TrapManagerScript>();
        if (!level.buildMode || manager.CanUndo || level.currentMoney != 0)
            throw new InvalidOperationException("Start in fresh Level2 shop");

        using var shop = new SerializedObject(manager);
        var traps = shop.FindProperty("trapList");
        SerializedProperty Entry(TrapType type) => Enumerable.Range(0, traps.arraySize)
            .Select(i => traps.GetArrayElementAtIndex(i))
            .Single(t => t.FindPropertyRelative("trapType").intValue == (int)type);

        float life = Read<PalisadeScript>(Entry(TrapType.Palisade), "life");
        float damage = Read<SpikesScript>(Entry(TrapType.Spikes), "damage");
        float speed = Read<TarScript>(Entry(TrapType.Tar), "slowPercentage");
        Check(manager.Describe(TrapType.Palisade), $"Absorbs {life} HP of damage\nBlocks enemies until it breaks");
        Check(manager.Describe(TrapType.Spikes), $"{damage} damage per trigger\nPair with Tar to slow enemies");
        Check(manager.Describe(TrapType.Tar), $"Slows enemies by {100 - speed * 100:0}%\nPair with Spikes for damage");

        var combo = shop.FindProperty("craftList").GetArrayElementAtIndex(0);
        float hit = Read<SpikeTarScript>(combo, "damage");
        float multiplier = Read<SpikeTarScript>(combo, "slowPercentage");
        Check(manager.DescribeCombo(), $"{hit} damage and {100 - multiplier * 100:0}% slower movement", 1);
        return "PASS: trap and combo descriptions match prefab effects and fit the line limits";
    }
}
