using System.Collections;
using Sortomaten.Art;
using Sortomaten.Audio;
using Sortomaten.Model;
using Sortomaten.Views;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sortomaten.Flow
{
    /// <summary>
    /// Styrer demo-vagten: stempel ind, formiddag (Sortomaten kigger med), middag (den gætter, fælderne
    /// udløses), fyraften (den sorterer alene, holdet har tre nødstop) og afsløringen til sidst.
    /// Al logik om læring ligger i <see cref="ShiftTimeline"/>; her er kun tid, animation og input.
    /// </summary>
    public sealed class ShiftDirector : MonoBehaviour
    {
        ShiftTimeline timeline;
        StationView station;
        BigScreenView big;
        TitleOverlay title;
        PhaseBanner banner;
        EndOverlay end;
        OperatorPanel op;
        HintView hint;
        float idleTime;
        bool usedDetector, usedScanner;

        Coroutine flow;
        bool spawning;
        int spawnIndex;
        float spawnTimer, spawnInterval;

        ItemView current;
        Guess currentGuess = Guess.None;
        bool acceptingChoice;
        Category? choice;
        bool choiceApproved;
        bool stopRequested;
        int approvals, stopsUsed;

        public ShiftTimeline Timeline => timeline;

        public void Init(StationView station, BigScreenView big, TitleOverlay title, PhaseBanner banner, EndOverlay end, OperatorPanel op, HintView hint)
        {
            this.station = station;
            this.big = big;
            this.title = title;
            this.banner = banner;
            this.end = end;
            this.op = op;
            this.hint = hint;

            timeline = new ShiftTimeline(new SortomatModel());
            timeline.Model.Learned += e => big.Wall.Add(e);
            timeline.Model.Cleared += () => big.Wall.Clear();
            timeline.Sorted += OnSorted;

            station.ItemDropped += OnItemDropped;
            station.Lever.Pulled += OnLeverPulled;
            station.Stop.Pressed += () => stopRequested = true;
            station.GuessVisibleAgain += () =>
            {
                if (acceptingChoice && currentGuess.HasGuess && timeline.Phase != Phase.Formiddag)
                    station.Badge.Show(currentGuess);
            };
            end.Replay += StartShift;
            op.Restart += StartShift;
            op.Next += SkipPhase;
        }

        public void StartShift()
        {
            if (flow != null)
                StopCoroutine(flow);
            ResetAll();
            flow = StartCoroutine(Run(true));
        }

        void ResetAll()
        {
            spawning = false;
            acceptingChoice = false;
            choice = null;
            stopRequested = false;
            approvals = 0;
            stopsUsed = 0;
            current = null;
            currentGuess = Guess.None;

            timeline.Reset();
            station.ClearAll();
            station.AllowManualSort = true;
            station.BeltRunning = true;
            station.ShowStop(false);
            station.SetCameraMode(0);
            hint.Hide();
            big.Robot.ResetView();
            big.Npc.ResetView();
            big.Npc.SetRunning(false);
            big.Purity.Set(1f, true);
            big.Clock.Set(Phase.StempelInd, 0f);
            title.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
            end.Hide();
            Sfx.Music(0f, 1f);
        }

        IEnumerator Run(bool withTitle)
        {
            if (withTitle)
                yield return title.Run();
            else
                Sfx.StartLoops();

            Sfx.Music(0.4f, 1f);
            yield return big.Robot.RollIn();
            yield return RunFrom(Phase.Formiddag);
        }

        IEnumerator RunFrom(Phase phase)
        {
            if (phase <= Phase.Formiddag)
                yield return TeamPhase(Phase.Formiddag);
            if (phase <= Phase.Middag)
                yield return TeamPhase(Phase.Middag);
            if (phase <= Phase.Fyraften)
                yield return Fyraften();
            yield return Finish();
        }

        // ---------- Formiddag og middag: holdet sorterer ----------

        IEnumerator TeamPhase(Phase phase)
        {
            timeline.NextPhase();
            big.Clock.Set(phase, 0f);
            big.Npc.SetRunning(true);
            big.Robot.SetMood(phase == Phase.Formiddag ? RobotMood.Watch : RobotMood.Idle);
            yield return banner.Show(phase);

            station.BeltSpeed = phase == Phase.Formiddag ? 38f : 48f;
            station.Scanner.LockWindow = phase == Phase.Formiddag ? 0.08f : 0.065f;
            Sfx.Music(0.4f, phase == Phase.Formiddag ? 1f : 1.06f);
            BeginSpawning(phase == Phase.Formiddag ? 9f : 8f);

            while (timeline.HasCurrentItem)
            {
                yield return WaitForArrival();
                current = station.Front;
                currentGuess = Guess.None;
                choice = null;
                choiceApproved = false;
                acceptingChoice = true;
                idleTime = 0f;
                usedDetector = usedScanner = false;

                if (phase == Phase.Middag)
                {
                    // Sortomaten kigger gennem kameraet, tænker og gætter med sikkerhedsviser og ligner-billeder.
                    station.SetCameraMode(2);
                    big.Robot.SetMood(RobotMood.Think);
                    Sfx.Babble();
                    yield return new WaitForSeconds(0.7f);
                    station.SetCameraMode(1);
                    if (choice == null)
                    {
                        currentGuess = timeline.GuessCurrent();
                        big.Robot.ShowGuess(currentGuess);
                        if (!current.IsDragging)
                            station.Badge.Show(currentGuess);
                        station.Lever.SetActive(currentGuess.HasGuess);
                    }
                }
                else
                {
                    // I formiddagen kigger Sortomaten bare med gennem kameraet.
                    station.SetCameraMode(1);
                    big.Robot.SetMood(RobotMood.Watch);
                }

                while (choice == null)
                    yield return null;

                acceptingChoice = false;
                station.Lever.SetActive(false);
                var category = choice.Value;
                var result = timeline.SortByTeam(category, choiceApproved);

                if (choiceApproved)
                {
                    approvals++;
                    big.Robot.SetMood(RobotMood.Proud);
                    big.Robot.ThumbsUp();
                }
                else if (currentGuess.HasGuess && category != currentGuess.Category)
                {
                    // Overrulet: et kort glitch, så er den lige så selvsikker igen. Den har ingen følelser.
                    big.Robot.Glitch();
                }
                else if (phase == Phase.Formiddag)
                {
                    big.Robot.Nod();
                    Sfx.Play("click", 0.4f, 1.8f);
                }

                PlayItemFlavor(result);
                yield return station.AnimateSort(current, category, result.IsCorrect ? ChuteReaction.Gulp : ChuteReaction.Cough);
                big.Robot.HideGuess(false);
                big.Clock.Set(phase, timeline.Index / (float)timeline.Sequence.Count);
                current = null;
                yield return new WaitForSeconds(0.3f);
                if (phase == Phase.Middag)
                    big.Robot.SetMood(RobotMood.Idle);
            }

            spawning = false;
            yield return new WaitForSeconds(0.6f);
        }

        // ---------- Fyraften: Sortomaten sorterer alene ----------

        IEnumerator Fyraften()
        {
            timeline.NextPhase();
            big.Clock.Set(Phase.Fyraften, 0f);
            big.Robot.SetMood(RobotMood.Idle);
            yield return banner.Show(Phase.Fyraften);

            station.ShowStop(true);
            station.BeltSpeed = 60f;
            station.AllowManualSort = false;
            Sfx.Music(0.4f, 1.12f);
            BeginSpawning(4.5f);

            while (timeline.HasCurrentItem)
            {
                yield return WaitForArrival();
                current = station.Front;
                choice = null;

                // Nødstoppet kan trykkes, fra tingen ankommer, til Sortomaten sorterer den.
                stopRequested = false;
                idleTime = 0f;
                station.Stop.SetArmed(current.Item.IsSortable);
                station.SetCameraMode(2);
                big.Robot.SetMood(RobotMood.Think);
                Sfx.Babble();
                yield return new WaitForSeconds(0.6f);
                station.SetCameraMode(1);
                currentGuess = timeline.GuessCurrent();
                big.Robot.ShowGuess(currentGuess);
                station.Badge.Show(currentGuess);

                // Nedtælling: holdet kan måle og råbe, og trykke nødstop, hvis de er sikre.
                const float countdown = 3f;
                for (float t = 0f; t < countdown && !stopRequested; t += Time.deltaTime)
                {
                    station.Badge.SetCountdown(1f - t / countdown);
                    yield return null;
                }

                station.Stop.SetArmed(false);
                station.Badge.SetCountdown(-1f);

                if (stopRequested && current.Item.IsSortable)
                {
                    stopsUsed++;
                    big.Robot.Glitch(0.6f);
                    station.BeltRunning = false;
                    station.AllowManualSort = true;
                    choice = null;
                    acceptingChoice = true;
                    while (choice == null)
                        yield return null;
                    acceptingChoice = false;
                    station.AllowManualSort = false;
                    station.BeltRunning = true;
                    var manual = timeline.SortByTeam(choice.Value);
                    PlayItemFlavor(manual);
                    yield return station.AnimateSort(current, choice.Value, manual.IsCorrect ? ChuteReaction.Gulp : ChuteReaction.Cough);
                }
                else if (!current.Item.IsSortable)
                {
                    var r = timeline.SortByRobot();
                    big.Robot.SetMood(RobotMood.Deal);
                    yield return station.AnimateSpitOut(current, r.Category);
                    yield return CursedFinale();
                }
                else
                {
                    var r = timeline.SortByRobot();
                    big.Robot.SetMood(RobotMood.Deal);
                    if (r.IsCorrect)
                    {
                        yield return station.AnimateSort(current, r.Category, ChuteReaction.Gulp, 0.35f);
                    }
                    else
                    {
                        // Komiske kædereaktioner, ikke straf. Sortomaten er lige glad.
                        PlayItemFlavor(r);
                        yield return station.AnimateSort(current, r.Category, ChuteReaction.Explode, 0.35f);
                        big.Robot.ThumbsUp();
                        yield return new WaitForSeconds(0.9f);
                    }
                }

                big.Robot.HideGuess(false);
                big.Clock.Set(Phase.Fyraften, timeline.Index / (float)timeline.Sequence.Count);
                current = null;
                yield return new WaitForSeconds(0.35f);
            }

            spawning = false;
        }

        IEnumerator CursedFinale()
        {
            Sfx.Play("alarm", 0.6f, 0.8f);
            for (int i = 0; i < 6; i++)
            {
                Fx.Flash(new Color(1f, 0.1f, 0.25f, 1f), 0.18f);
                big.Robot.Glitch(0.2f);
                Fx.Shake(3f, 0.2f);
                yield return new WaitForSeconds(0.28f);
            }

            if (current != null)
            {
                var teddy = current;
                yield return Tween.Co(0.4f, t => teddy.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, 0f, t), null, Ease.InQuad);
                Fx.Smoke(Fx.CenterOf(teddy.Rect), 12, new Color(0.5f, 0.1f, 0.2f, 0.9f));
                Destroy(teddy.gameObject);
            }
        }

        IEnumerator Finish()
        {
            if (timeline.Phase == Phase.Fyraften)
                timeline.NextPhase();
            spawning = false;
            station.ShowStop(false);
            station.SetCameraMode(0);
            hint.Hide();
            big.Npc.SetRunning(false);
            big.Clock.Set(Phase.Slut, 1f);
            yield return big.Robot.PowerDown();
            big.Wall.Reveal();
            Sfx.Music(0.2f, 0.9f);
            yield return new WaitForSeconds(0.4f);
            end.Show(timeline, approvals, stopsUsed);
        }

        // ---------- Hjælpere ----------

        IEnumerator WaitForArrival()
        {
            while (station.Front == null || !station.Front.Arrived)
                yield return null;
        }

        void BeginSpawning(float interval)
        {
            spawnIndex = 0;
            spawnInterval = interval;
            spawning = true;
            SpawnNext();
        }

        void SpawnNext()
        {
            var seq = timeline.Sequence;
            if (spawnIndex >= seq.Count)
                return;
            station.Spawn(ItemCatalog.Get(seq[spawnIndex]));
            spawnIndex++;
            spawnTimer = spawnInterval;
        }

        static void PlayItemFlavor(SortResult r)
        {
            switch (r.Item.Id)
            {
                case "badeand": Sfx.Play("squeak", 0.6f); break;
                case "chipspose": Sfx.Play("crunch", 0.6f); break;
            }
        }

        void OnSorted(SortResult r)
        {
            big.Purity.Set(timeline.Purity.Value);
            if (r.SortedBy == SortedBy.Npc)
                big.Npc.OnNpcSorted(r.TeamId, r.Category);
        }

        void OnItemDropped(ItemView item, Category category)
        {
            if (acceptingChoice && item == current && choice == null)
            {
                choice = category;
                choiceApproved = false;
            }
        }

        void OnLeverPulled()
        {
            if (acceptingChoice && choice == null && currentGuess.HasGuess && timeline.Phase == Phase.Middag)
            {
                choice = currentGuess.Category;
                choiceApproved = true;
            }
        }

        // ---------- Til operatøren og automatiske tests ----------

        /// <summary>Venter vagten på, at holdet vælger en skakt?</summary>
        public bool WaitingForTeam => acceptingChoice && choice == null && station.AllowManualSort;

        /// <summary>Kan holdet trykke nødstop lige nu?</summary>
        public bool StopArmed => timeline.Phase == Phase.Fyraften && current != null && !stopRequested && station.Stop.Armed;

        public Guess CurrentGuess => currentGuess;

        public bool Finished => end.gameObject.activeSelf;

        public void OperatorSort(Category category)
        {
            if (WaitingForTeam)
                choice = category;
        }

        public void OperatorApprove() => OnLeverPulled();

        public void OperatorStop()
        {
            if (StopArmed)
                station.Stop.Press();
        }

        public void OperatorStamp() => title.Tap();

        public string Describe() =>
            $"{timeline.Phase} #{timeline.Index}/{timeline.Sequence.Count} ting={(timeline.CurrentItem != null ? timeline.CurrentItem.Id : "-")} " +
            $"gæt={currentGuess} venter={WaitingForTeam} renhed={timeline.Purity.Value:P0} eksempler={timeline.Model.Memory.Count}";

        /// <summary>Operatør: gør resten af fasen færdig med det samme og fortsæt med næste fase.</summary>
        public void SkipPhase()
        {
            if (flow != null)
                StopCoroutine(flow);

            var phase = timeline.Phase;
            spawning = false;
            acceptingChoice = false;
            choice = null;
            title.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);

            switch (phase)
            {
                case Phase.StempelInd:
                    flow = StartCoroutine(Run(false));
                    return;
                case Phase.Formiddag:
                case Phase.Middag:
                    while (timeline.HasCurrentItem)
                        timeline.SortByTeam((Category)(int)timeline.CurrentItem.Material);
                    break;
                case Phase.Fyraften:
                    while (timeline.HasCurrentItem)
                        timeline.SortByRobot();
                    break;
                case Phase.Slut:
                    StartShift();
                    return;
            }

            station.ClearAll();
            station.AllowManualSort = true;
            station.BeltRunning = true;
            station.ShowStop(false);
            big.Robot.HideGuess(true);
            big.Robot.SetMood(RobotMood.Idle);
            current = null;
            flow = StartCoroutine(RunFrom(phase + 1));
        }

        void Update()
        {
            if (spawning)
            {
                spawnTimer -= Time.deltaTime;
                bool empty = station.QueueCount == 0;
                if (spawnIndex < timeline.Sequence.Count && (empty || (spawnTimer <= 0f && station.QueueCount < 3)))
                    SpawnNext();
            }

            var front = station.Front;
            if (front != null)
                big.Robot.LookAt(Fx.CenterOf(front.Rect));
            else
                big.Robot.StopLooking();

            TrackIdle();
            UpdateHints();
            HandleKeys();
        }

        void TrackIdle()
        {
            bool pressed = false;
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
                pressed = true;
            var touches = Touchscreen.current;
            if (touches != null)
            {
                foreach (var touch in touches.touches)
                {
                    if (touch.press.wasPressedThisFrame)
                        pressed = true;
                }
            }

            if (station.Detector.InUse)
                usedDetector = true;
            if (station.Scanner.InUse)
                usedScanner = true;

            if (pressed || station.Detector.InUse || station.Scanner.InUse)
                idleTime = 0f;
            else
                idleTime += Time.deltaTime;
        }

        /// <summary>
        /// Spøgelseshånden: kun i de første ting af hver fase, og kun når ingen har rørt noget et stykke tid.
        /// Den viser bevægelsen, aldrig svaret.
        /// </summary>
        void UpdateHints()
        {
            var item = station.Front;
            bool fyraftenStop = timeline.Phase == Phase.Fyraften && StopArmed;
            if ((!acceptingChoice && !fyraftenStop) || item == null || !item.Arrived || item.IsDragging || op.Visible)
            {
                hint.Hide();
                return;
            }

            Vector2 ItemPos() => item != null ? Fx.CenterOf(item.Rect) : Vector2.zero;
            switch (timeline.Phase)
            {
                case Phase.Formiddag:
                    if (timeline.Index >= 2 || idleTime < 3f)
                    {
                        hint.Hide();
                        return;
                    }

                    // Vis kun det næste trin, holdet ikke har prøvet: stav, knap, træk ned i en skakt.
                    if (!usedDetector)
                        hint.Sweep(() => Fx.CenterOf(station.Detector.Wand) + new Vector2(0f, -36f), () => ItemPos() + new Vector2(0f, -36f));
                    else if (!usedScanner && !station.Scanner.Locked)
                        hint.Circle(() => Fx.CenterOf(station.Scanner.KnobRect), 13f);
                    else
                        hint.Drag(ItemPos, station.ChutesCenterFx);
                    break;

                case Phase.Middag:
                    if (timeline.Index >= 2 || !station.Lever.Active || idleTime < 3.5f)
                    {
                        hint.Hide();
                        return;
                    }

                    hint.Drag(() => Fx.CenterOf(station.Lever.KnobRect), () => Fx.CenterOf(station.Lever.KnobRect) + new Vector2(0f, -30f));
                    break;

                case Phase.Fyraften:
                    if (timeline.Index >= 1 || !StopArmed || idleTime < 1.2f)
                    {
                        hint.Hide();
                        return;
                    }

                    hint.Tap(() => Fx.CenterOf(station.Stop.ButtonRect));
                    break;

                default:
                    hint.Hide();
                    break;
            }
        }

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return;

            if (kb.rKey.wasPressedThisFrame)
                StartShift();
            if (kb.nKey.wasPressedThisFrame)
                SkipPhase();
            if (kb.oKey.wasPressedThisFrame)
                op.Toggle(!op.Visible);
            if (kb.spaceKey.wasPressedThisFrame && title.gameObject.activeSelf)
                title.Tap();

            // Operatørhjælp: 1–4 sorterer tingen på båndet i den skakt.
            if (acceptingChoice && choice == null && station.AllowManualSort)
            {
                if (kb.digit1Key.wasPressedThisFrame) choice = Category.Metal;
                else if (kb.digit2Key.wasPressedThisFrame) choice = Category.Plast;
                else if (kb.digit3Key.wasPressedThisFrame) choice = Category.PapirPap;
                else if (kb.digit4Key.wasPressedThisFrame) choice = Category.Mad;
                else if (kb.gKey.wasPressedThisFrame) OnLeverPulled();
            }
        }
    }
}
