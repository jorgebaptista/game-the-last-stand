using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Run from Menu after starting Play Mode at Splash.
public static class CreditsTest
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    private static void ClickSkip(bool win)
    {
        var roll = Object.FindFirstObjectByType<CreditsScript>();
        Check(roll && roll.winGame == win, "Wrong credits screen");
        var skip = roll.transform.Find("Skip credits").GetComponent<Button>();
        Check(skip.GetComponentInChildren<Text>().text == "Skip (Esc)", "Missing Escape hint");
        var events = EventSystem.current;
        var pointer = new PointerEventData(events) { position = skip.transform.position };
        var hits = new List<RaycastResult>();
        events.RaycastAll(pointer, hits);
        Check(hits.Count > 0 && hits[0].gameObject == skip.gameObject,
            $"Skip blocked at {pointer.position} by {(hits.Count > 0 ? hits[0].gameObject.name : "no raycast target")}");
        ExecuteEvents.Execute(skip.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        Check(!roll.isActiveAndEnabled && roll.transform.parent.gameObject.activeInHierarchy, "Skip closed the wrong object");
    }

    public static async Task<string> Run()
    {
        GameObject.Find("Main Menu/Buttons/Extras").GetComponent<Button>().onClick.Invoke();
        var button = GameObject.Find("Extras Menu/Buttons/Credits").GetComponent<Button>();
        button.onClick.Invoke();
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
        ClickSkip(false);
        Check(button.isActiveAndEnabled, "Extras was not restored");
        button.onClick.Invoke();
        float start = Time.realtimeSinceStartup;
        while (!button.isActiveAndEnabled && Time.realtimeSinceStartup - start < 19)
            await Awaitable.NextFrameAsync();
        float elapsed = Time.realtimeSinceStartup - start;
        Check(button.isActiveAndEnabled && elapsed > 14 && elapsed < 16, $"Unexpected scroll duration {elapsed}s");
        SceneManagerScript.instance.LoadMenuAndCredits();
        await Awaitable.WaitForSecondsAsync(.8f);
        ClickSkip(true);
        // The menu logo pulls into place before its buttons activate.
        float deadline = Time.realtimeSinceStartup + 4;
        while (!GameObject.Find("Main Menu") && Time.realtimeSinceStartup < deadline)
            await Awaitable.NextFrameAsync();
        Check(GameObject.Find("Main Menu") && SceneManagerScript.instance.gameObject.activeInHierarchy,
            "Missing menu or scene manager after victory");
        return $"PASS: {elapsed:F1}s credits, clickable skip, Extras return and campaign exit";
    }
}
