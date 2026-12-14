#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unscrew.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Unscrew.Game
{
    /// <summary>
    /// Test aid for development builds: plays levels and saves screenshots.
    /// Unscrew3D.exe -autoplay 1,7b,9s -shots C:/some/folder -quit
    /// "7" plays the stored solution, "7b" tries every booster, "9s" plays badly until the rescue screen shows,
    /// "7t" taps all over every screw head and counts the misses.
    /// </summary>
    public sealed class AutoPlayer : MonoBehaviour
    {
        const float TapEvery = 0.3f;
        string folder;
        GameApp app;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Arg("-autoplay") != null) new GameObject("AutoPlayer").AddComponent<AutoPlayer>();
        }

        static string Arg(string name)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i < 0 ? null : i + 1 < a.Length ? a[i + 1] : "";
        }

        IEnumerator Start()
        {
            folder = Arg("-shots") ?? Application.persistentDataPath;
            Directory.CreateDirectory(folder);
            app = FindObjectOfType<GameApp>();
            while (!app.IsReady) yield return null;
            yield return new WaitForSeconds(0.4f);
            yield return Shot("home");

            foreach (string item in Arg("-autoplay").Split(','))
            {
                char mode = char.IsLetter(item[item.Length - 1]) ? item[item.Length - 1] : ' ';
                int index = int.Parse(item.TrimEnd('b', 's', 't')) - 1;
                LevelData level = app.Library.Levels[index];
                app.StartLevel(index);
                if (level.hard) { yield return new WaitForSeconds(0.7f); yield return Shot(level.id + "_intro"); }
                yield return new WaitForSeconds(level.hard ? 1.6f : 0.9f);
                yield return Shot(level.id + "_start");
                app.CloseDialog();
                yield return new WaitForSeconds(0.3f);
                if (mode == 't') yield return CheckPicking(level.id);

                if (mode == 't') { }
                else if (mode == 'b') yield return TryBoosters(level.id);
                else if (mode == 's') yield return PlayBadly(level.id);
                else yield return PlaySolution(level);

                app.GoHome();
                app.CloseDialog();
                yield return new WaitForSeconds(0.3f);
            }
            yield return Shot("home_after");
            if (Arg("-quit") != null) Application.Quit();
        }

        /// <summary>Taps all over every head that can be seen, from six sides. Each tap must select that screw.</summary>
        IEnumerator CheckPicking(string id)
        {
            LevelView view = app.View;
            Camera cam = view.Camera;
            int points = 0, missed = 0, other = 0, underUi = 0, screws = 0, dead = 0;
            float smallest = float.MaxValue;
            var pointer = new PointerEventData(EventSystem.current);
            var ui = new List<RaycastResult>();
            for (int side = 0; side < 6; side++)
            {
                for (int s = 0; s < view.State.Def.ScrewCount; s++)
                {
                    Transform t = view.Model.Screws[s].transform;
                    if (Vector3.Dot(t.up, cam.transform.position - view.Model.Screws[s].HeadPosition) <= 0) continue;
                    int seen = 0, hit = 0;
                    for (int ring = 0; ring < 4; ring++)
                        for (int i = 0; i < (ring == 0 ? 1 : 12); i++)
                        {
                            float r = ProcMesh.HeadRadius * 0.84f * ring / 3f, angle = i * Mathf.PI / 6f;
                            Vector3 point = t.TransformPoint(Mathf.Cos(angle) * r, ProcMesh.HeadHeight, Mathf.Sin(angle) * r);
                            if (!view.IsVisible(point)) continue;
                            seen++;
                            Vector2 screen = cam.WorldToScreenPoint(point);
                            int picked = view.PickScrew(screen);
                            if (picked == s) hit++;
                            else if (picked < 0) missed++;
                            // A head in front covers this point, so picking that one is right.
                            else if (Vector3.Distance(view.Model.Screws[picked].HeadPosition, cam.transform.position) < Vector3.Distance(point, cam.transform.position)) seen--;
                            else other++;
                            pointer.position = screen;
                            EventSystem.current.RaycastAll(pointer, ui);
                            if (ui.Count > 0) underUi++;
                        }
                    points += seen;
                    if (seen < 12) continue;
                    screws++;
                    if (hit == 0) dead++;
                    smallest = Mathf.Min(smallest, Vector2.Distance(cam.WorldToScreenPoint(t.position), cam.WorldToScreenPoint(t.position + cam.transform.right * ProcMesh.HeadRadius * t.lossyScale.x)) * 2);
                }
                view.RotateBy(new Vector2(0.2f, side % 2 == 0 ? 0.08f : -0.08f));
                yield return new WaitForSeconds(0.9f);
            }
            Debug.Log($"AUTOPLAY {id} taps: {points} points on heads, {missed} hit nothing, {other} hit another screw, {underUi} under buttons; " +
                      $"{dead} of {screws} well visible heads cannot be tapped; smallest head {smallest:0} px wide on a {Screen.width} px screen");
            view.Recenter();
            yield return new WaitForSeconds(0.8f);
        }

        IEnumerator PlaySolution(LevelData level)
        {
            string[] solution = level.meta?.solution ?? Array.Empty<string>();
            float begin = Time.realtimeSinceStartup, worst = 0;
            int frames = Time.frameCount;
            for (int i = 0; i < solution.Length; i++)
            {
                app.TapScrew(app.View.State.Def.ScrewIndex(solution[i]));
                for (float t = 0; t < TapEvery; t += Time.deltaTime) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
                if (i == solution.Length / 3 || i == solution.Length * 2 / 3) { yield return Shot($"{level.id}_tap{(i < solution.Length / 2 ? "A" : "B")}"); yield return null; }
            }
            float fps = (Time.frameCount - frames) / (Time.realtimeSinceStartup - begin);
            LevelState st = app.View.State;
            Debug.Log($"AUTOPLAY {level.id}: {st.Status}, {st.RemovedCount}/{st.Def.ScrewCount} screws, {fps:0} fps, slowest frame {worst * 1000:0} ms");
            float waited = 0;
            while (FindObjectOfType<WinScreen>() == null && waited < 15) { waited += Time.deltaTime; yield return null; }
            Debug.Log($"AUTOPLAY {level.id}: win screen after {waited:0.0} s");
            yield return new WaitForSeconds(0.8f);
            yield return Shot(level.id + "_win");
        }

        IEnumerator TryBoosters(string id)
        {
            LevelState st = app.View.State;
            for (int i = 0; i < 3 && PickMove(st) is int s && s >= 0; i++) { app.TapScrew(s); yield return new WaitForSeconds(0.7f); }
            yield return Shot(id + "_buffer");
            app.OnBoosterButton(BoosterType.Drill);
            yield return new WaitForSeconds(0.6f);
            app.OnBoosterButton(BoosterType.Broom);
            yield return new WaitForSeconds(0.9f);
            yield return Shot(id + "_drill_broom");
            app.OnBoosterButton(BoosterType.Hammer);
            yield return new WaitForSeconds(0.3f);
            for (int s = 0; s < st.Def.ScrewCount; s++)
            {
                ScrewView v = app.View.Model.Screws[s];
                if (!st.IsFree(s) || Vector3.Dot(v.transform.up, Vector3.back) < 0.5f || !app.View.IsVisible(v.HeadPosition)) continue;
                app.OnTap(app.View.Camera.WorldToScreenPoint(v.HeadPosition));
                break;
            }
            yield return new WaitForSeconds(1.2f);
            yield return Shot(id + "_hammer");
            int before = st.RemovedCount;
            app.OnBoosterButton(BoosterType.Magnet);
            yield return new WaitForSeconds(0.45f);
            yield return Shot(id + "_magnet");
            yield return new WaitForSeconds(1.5f);
            Debug.Log($"AUTOPLAY {id} boosters: buffer {st.BufferUsed}/{st.BufferCapacity}, side tray {st.SideTrayCount}, basket {st.BasketCount}, magnet took {st.RemovedCount - before}, {st.Status}");
        }

        IEnumerator PlayBadly(string id)
        {
            LevelState st = app.View.State;
            foreach (int s in FindLosingMoves(st)) { app.TapScrew(s); yield return new WaitForSeconds(TapEvery); }
            yield return new WaitForSeconds(2.5f);
            yield return Shot(id + "_rescue");
            Debug.Log($"AUTOPLAY {id} bad play: {st.Status}, buffer {st.BufferUsed}/{st.BufferCapacity}, {st.RemovedCount}/{st.Def.ScrewCount}");
            app.OnBoosterButton(BoosterType.Broom);
            app.CloseDialog();
            yield return new WaitForSeconds(1f);
            yield return Shot(id + "_rescued");
            Debug.Log($"AUTOPLAY {id} after broom: {st.Status}, buffer {st.BufferUsed}/{st.BufferCapacity}");
        }

        /// <summary>Random games on a copy until one gets stuck.</summary>
        static List<int> FindLosingMoves(LevelState from)
        {
            var rng = new System.Random(5);
            for (int game = 0; game < 2000; game++)
            {
                LevelState st = from.Clone();
                var moves = new List<int>();
                var legal = new List<int>();
                while (st.Status == GameStatus.Playing)
                {
                    legal.Clear();
                    for (int s = 0; s < st.Def.ScrewCount; s++) if (st.IsLegalMove(s)) legal.Add(s);
                    moves.Add(legal[rng.Next(legal.Count)]);
                    st.TryRemove(moves[moves.Count - 1]);
                }
                if (st.Status == GameStatus.Stuck) return moves;
            }
            return new List<int>();
        }

        /// <summary>A free screw that has no open box, or -1.</summary>
        static int PickMove(LevelState st)
        {
            for (int s = 0; s < st.Def.ScrewCount; s++)
            {
                if (st.IsLegalMove(s) && st.FindOpenSlot(st.Def.ScrewColor[s]) < 0) return s;
            }
            return -1;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
#endif
