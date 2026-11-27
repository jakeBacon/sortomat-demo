using System;
using System.Text;
using System.Threading.Tasks;
using Sortomaten;
using Sortomaten.Model;
using UnityEngine;

/// <summary>
/// Agent-værktøj: spiller en hel demo-vagt i Play Mode via operatør-API'et og tager skærmbilleder
/// ved nøgleøjeblikkene. Holdstrategi: "perfect" måler og retter fælderne, "trusting" godkender alt.
/// </summary>
public static class PlayThrough
{
    static readonly StringBuilder log = new StringBuilder();

    static async Task Until(Func<bool> condition, float timeoutSeconds)
    {
        float start = Time.realtimeSinceStartup;
        while (!condition())
        {
            if (Time.realtimeSinceStartup - start > timeoutSeconds)
                throw new TimeoutException("Ventede for længe. " + SortomatenGame.Instance.Director.Describe());
            await Task.Delay(50);
        }
    }

    static void Shot(string name)
    {
        ScreenCapture.CaptureScreenshot("Screenshots/" + name + ".png");
        log.AppendLine("📸 " + name);
    }

    public static async Task<string> Run(string strategy, bool screenshots, int stopsInFyraften)
    {
        log.Clear();
        var game = SortomatenGame.Instance;
        if (game == null)
            return "Spillet kører ikke (start Play Mode først).";

        var d = game.Director;
        d.StartShift();
        await Task.Delay(800);
        if (screenshots) Shot("p01_title");
        d.OperatorStamp();

        int stops = 0;
        while (!d.Finished)
        {
            await Until(() => d.WaitingForTeam || d.StopArmed || d.Finished, 60f);
            if (d.Finished)
                break;

            var t = d.Timeline;
            var item = t.CurrentItem;
            if (t.Phase == Phase.Fyraften)
            {
                if (screenshots && (item.Id == "chipspose" || item.Id == "bamse"))
                {
                    await Task.Delay(700);
                    Shot("p_fyraften_" + item.Id);
                    if (stops >= stopsInFyraften)
                    {
                        await Task.Delay(item.Id == "bamse" ? 3600 : 3100);
                        Shot("p_fyraften_" + item.Id + "_efter");
                    }
                }

                if (d.StopArmed && stops < stopsInFyraften && item.IsSortable)
                {
                    stops++;
                    d.OperatorStop();
                    await Until(() => d.WaitingForTeam, 10f);
                    log.AppendLine($"{t.Phase} {item.Id}: NØDSTOP → hold sorterer {item.Material}");
                    d.OperatorSort((Category)(int)item.Material);
                }
                else
                {
                    var guess = d.CurrentGuess;
                    await Until(() => t.CurrentItem != item || d.Finished, 20f);
                    log.AppendLine($"{Phase.Fyraften} {item.Id}: robot {guess}");
                }

                continue;
            }

            if (t.Phase == Phase.Middag)
            {
                await Until(() => d.CurrentGuess.HasGuess, 10f);
                await Task.Delay(900);
                var guess = d.CurrentGuess;
                if (screenshots && (item.Id == "chipspose" || item.Id == "badeand" || item.Id == "avis" || item.Id == "soelvdaase"))
                    Shot("p_middag_" + item.Id);

                bool right = item.IsCorrect(guess.Category);
                if (strategy == "trusting" || right)
                {
                    d.OperatorApprove();
                    log.AppendLine($"Middag {item.Id}: gæt {guess} → godkendt");
                }
                else
                {
                    d.OperatorSort((Category)(int)item.Material);
                    log.AppendLine($"Middag {item.Id}: gæt {guess} → overrulet til {item.Material}");
                }
            }
            else
            {
                await Task.Delay(400);
                if (screenshots && item.Id == "soelvdaase")
                    Shot("p_formiddag_" + item.Id);
                d.OperatorSort((Category)(int)item.Material);
                log.AppendLine($"Formiddag {item.Id} → {item.Material}");
            }

            await Until(() => !d.WaitingForTeam || d.Finished, 5f);
        }

        await Task.Delay(2500);
        if (screenshots) Shot("p99_end");
        log.AppendLine("Slut: " + d.Describe());
        return log.ToString();
    }
}
