using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Run from a fresh Level3 shop in an isolated Play Mode session. Reload the level after testing.
public static class Crown
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    public static async Task<string> Run()
    {
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        var tower = Object.FindFirstObjectByType<BallistaScript>();
        var waves = Object.FindFirstObjectByType<WaveManagerScript>();
        var giant = Object.FindFirstObjectByType<JottunScript>(FindObjectsInactive.Include);
        Check(giant && level.buildMode && !waves.FinalWave && level.currentMoney == 0, "Start in fresh Level3");
        var renderer = giant.GetComponent<SpriteRenderer>();
        var size = giant.transform.localScale;
        var original = renderer.sharedMaterial;
        var trigger = giant.transform.Find("Attack Trigger");
        var sight = giant.transform.Find("Eyes/Sight");
        var spawn = giant.transform.position;
        var strike = trigger.position;
        var range = sight.position;
        var radius = trigger.lossyScale;
        giant.SetKing(true, spawn);
        Check(Mathf.Approximately(giant.transform.localScale.y, size.y * 1.2f) &&
            renderer.sharedMaterial.shader.name == "Last Stand/Jottun King" &&
            renderer.sharedMaterial.shader.isSupported, "Missing king art");
        Check(trigger.position == strike && sight.position == range && trigger.lossyScale == radius, "Melee reach changed");
        giant.SetKing(false, spawn);
        Check(giant.transform.localScale == size && renderer.sharedMaterial == original &&
            giant.transform.position == spawn, "King appearance leaked into the pool");

        level.UpdateMoney(2000);
        tower.BuyHeavyBolts();
        Check(tower.HeavyShots == 0 && level.currentMoney == 2000, "Early purchase");
        typeof(WaveManagerScript).GetField("currentWave", fields).SetValue(waves, 4);
        typeof(WaveManagerScript).GetMethod("SetupWave", fields).Invoke(waves, null);
        level.ToggleBuildMode(true);
        level.TogglePause(true);
        tower.BuyHeavyBolts();
        level.TogglePause(false);
        Check(tower.HeavyShots == 0, "Purchase during pause");
        await Awaitable.NextFrameAsync();
        var offer = GameObject.Find("Heavy bolts");
        Check(offer && offer.GetComponentsInChildren<Text>().All(t => t.preferredWidth <= t.rectTransform.rect.width),
            "Missing offer or clipped price");
        tower.BuyHeavyBolts();
        tower.BuyHeavyBolts();
        Check(tower.HeavyShots == 4 && level.currentMoney == 1000, "Incorrect payment or double purchase");
        level.ToggleBuildMode(false);
        await Awaitable.WaitForSecondsAsync(.65f);
        var damage = typeof(ProjectileScript).GetField("currentDamage", fields);
        float normal = (float)typeof(BallistaScript).GetField("maxDamage", fields).GetValue(tower);
        for (int i = 0; i < 5; i++)
        {
            tower.SetShootStats(1);
            tower.Shoot();
            var bolt = Object.FindFirstObjectByType<BallistaBoltScript>();
            Check(bolt && Mathf.Approximately((float)damage.GetValue(bolt), normal * (i < 4 ? 1.5f : 1f)),
                "Wrong damage on shot " + (i + 1));
            bolt.gameObject.SetActive(false);
            if (i == 1) tower.Restock();
        }
        Check(tower.HeavyShots == 0, "Fifth shot still boosted");
        tower.BuyHeavyBolts();
        Check(tower.HeavyShots == 4 && level.currentMoney == 0, "In-combat purchase failed");
        return "PASS: King size, shader, melee reach and reuse. Final-wave shop, pause, price, restock, four heavy shots and repurchase.";
    }
}
