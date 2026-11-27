#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class CinematicReviewProbe : MonoBehaviour
    {
        private TableView view;
        private string folder;
        private void Awake()
        {
            Application.runInBackground = true;
            AudioListener.volume = 0;
            view = FindFirstObjectByType<TableView>();
            Application.logMessageReceived += OnLog;
        }
        private void OnDestroy() { Application.logMessageReceived -= OnLog; Time.captureDeltaTime = 0; }
        private void OnLog(string message, string trace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception) return;
            Debug.Log("[CinematicQA] FAILED " + message + " " + trace);
            UnityEditor.EditorApplication.Exit(1);
        }
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("[CinematicQA] " + message);
        }
        private void Capture(string name)
        {
            var rt = new RenderTexture(1280, 720, 24);
            view.tableCamera.targetTexture = rt;
            view.tableCamera.Render(); view.tableCamera.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            RenderTexture.active = null; view.tableCamera.targetTexture = null;
            Destroy(image); Destroy(rt);
        }
        private IEnumerator Start()
        {
            yield return null;
            Time.captureDeltaTime = 1f / 60f;
            FindFirstObjectByType<GameScreen>().enabled = false;
            view.HideLoadPreview();
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../CapturasQA/Cinematica"));
            Directory.CreateDirectory(folder);
            for (int seat = 0; seat < 2; seat++)
            {
                view.SetSeat(seat); view.cameraRig.SetSeat(seat, true);
                yield return null;
                Capture("Ambiente_J" + (seat + 1));
            }
            var lamps = FindObjectsByType<LampFlicker>(FindObjectsSortMode.None);
            Check(lamps.Length == 5, "Ceiling lights are missing");
            foreach (var fixture in lamps)
                Check(fixture.tubes.Length > 0 && !fixture.source.enabled && fixture.source.intensity == 0, "Ceiling light starts on");
            var lamp = lamps[0];
            typeof(LampFlicker).GetField("nextFlash", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(lamp, Time.time + .05f);
            float maximum = 0;
            float end = Time.time + .55f;
            while (Time.time < end)
            {
                maximum = Mathf.Max(maximum, lamp.source.intensity);
                yield return null;
            }
            Check(maximum > .1f && !lamp.source.enabled && lamp.source.intensity == 0, "Ceiling flash did not return to darkness");
            Debug.Log("[CinematicQA] PASS five ceiling lights start off, flash and return to darkness");
            var fill = GameObject.Find("Relleno_partida_J1").GetComponent<Light>();
            float normalLight = fill.intensity;
            float normalReflection = RenderSettings.reflectionIntensity;
            float normalFov = view.tableCamera.fieldOfView;
            for (int test = 0; test < 4; test++)
            {
                int shooter = test < 2 ? 0 : 1;
                int target = test % 2 == 0 ? 1 - shooter : shooter;
                var actor = shooter == 0 ? view.guille : view.raul;
                var hit = view.players[target].GetComponent<PlayerHitEffect>();
                view.ResetFigures();
                view.SetSeat(shooter);
                yield return new WaitForSeconds(.55f);
                view.Aim(shooter);
                yield return new WaitForSeconds(1.85f);
                view.PreviewTarget(shooter, target);
                yield return new WaitForSeconds(.5f);
                Vector3 relativePosition = hit.chair.InverseTransformPoint(hit.transform.position);
                Quaternion relativeRotation = Quaternion.Inverse(hit.chair.rotation) * hit.transform.rotation;
                int shots = 0, finished = 0;
                bool smokeChecked = false, shockSeen = false, flashSaved = false;
                bool weaponReleased = false, weaponLanded = false;
                Vector3 dropStart = Vector3.zero, dropEnd = Vector3.zero;
                float dimmest = normalReflection, closest = normalFov;
                bool fallCaptured = false, recoveryCaptured = false, fallVisible = false;
                float firedAt = 0;
                Vector3 muzzle = Vector3.zero;
                view.Fire(shooter, target, true, test == 3 ? 0 : 1, () => {
                    shots++;
                    firedAt = Time.time;
                    muzzle = actor.muzzle.position;
                    Check(Mathf.Abs(actor.frame - 55) < .1f, "Shot particle cue is not frame 55");
                }, () => finished++);
                float deadline = Time.time + 12f;
                while (finished == 0 && Time.time < deadline)
                {
                    Check(Vector3.Distance(hit.chair.InverseTransformPoint(hit.transform.position), relativePosition) < .002f,
                        "Body moved through its chair");
                    Check(Quaternion.Angle(Quaternion.Inverse(hit.chair.rotation) * hit.transform.rotation, relativeRotation) < .2f,
                        "Body rotated independently through the backrest");
                    var effect = actor.flash.GetComponent<MuzzleParticles>();
                    dimmest = Mathf.Min(dimmest, RenderSettings.reflectionIntensity);
                    closest = Mathf.Min(closest, view.tableCamera.fieldOfView);
                    var loose = GameObject.Find("Pistola_soltada");
                    if (loose != null)
                    {
                        var bounds = loose.GetComponent<BoxCollider>().bounds;
                        if (!weaponReleased) dropStart = bounds.center;
                        weaponReleased = true;
                        dropEnd = bounds.center;
                        Check(bounds.min.y > -.035f, "Dropped weapon went through the floor");
                        weaponLanded |= bounds.min.y < .04f && loose.GetComponent<Rigidbody>().linearVelocity.magnitude < .4f;
                        if (bounds.center.y < .80f && bounds.center.y > .20f)
                        {
                            Vector3 camera = view.tableCamera.transform.position;
                            Vector3 viewport = view.tableCamera.WorldToViewportPoint(bounds.center);
                            bool inFrame = viewport.z > 0 && viewport.x > .06f && viewport.x < .94f && viewport.y > .06f && viewport.y < .94f;
                            if (inFrame)
                            {
                                bool blocked = Physics.Linecast(camera, bounds.center, out var obstruction, ~0, QueryTriggerInteraction.Ignore);
                                fallVisible |= !blocked || obstruction.collider.gameObject == loose;
                            }
                            if (!fallCaptured && fallVisible)
                            {
                                fallCaptured = true;
                                Capture("Caida_" + test);
                            }
                        }
                    }
                    if (shots > 0 && Time.time - firedAt > .012f && !flashSaved && effect.Smoke != null)
                    {
                        flashSaved = true;
                        var fire = new ParticleSystem.Particle[20];
                        int fireCount = effect.Flame.GetParticles(fire);
                        Check(fireCount >= 10 && effect.burstLight.enabled && effect.burstLight.intensity > .35f, "Flash or light missing at shot cue");
                        for (int p = 0; p < fireCount; p++)
                            Check(Vector3.Distance(fire[p].position, muzzle) < .12f, "Fire detached from barrel");
                        Capture("Fogonazo_" + test);
                    }
                    if (shots > 0 && Time.time - firedAt > .14f && !smokeChecked)
                    {
                        smokeChecked = true;
                        Check(effect.Smoke != null && effect.Smoke.particleCount > 0, "Smoke disappeared with muzzle flash");
                        var particles = new ParticleSystem.Particle[40];
                        int count = effect.Smoke.GetParticles(particles);
                        for (int p = 0; p < count; p++)
                            Check(Vector3.Distance(particles[p].position, muzzle) < .22f, "Smoke emitted away from the barrel");
                        Capture("Humo_" + test);
                    }
                    if (hit.defibrillator.Discharging && !shockSeen)
                    {
                        shockSeen = true;
                        Check(hit.defibrillator.InContact, "Electric discharge started before paddle contact");
                        for (int i = 0; i < 2; i++)
                        {
                            Check(hit.defibrillator.leads[i].enabled, "Flexible cable missing during shock");
                            Check(Vector3.Distance(hit.defibrillator.paddles[i].position, hit.defibrillator.contacts[i].position) < .003f,
                                "Paddle not at its chest contact");
                        }
                        Capture("Desfibrilador_" + test);
                    }
                    if (shockSeen && test != 3 && !recoveryCaptured && view.tableCamera.fieldOfView > normalFov - 2)
                    {
                        recoveryCaptured = true;
                        Capture("Recuperacion_" + test);
                    }
                    yield return null;
                }
                Check(shots == 1 && finished == 1 && smokeChecked && shockSeen, "Shot sequence incomplete");
                Check(dimmest < normalReflection * .48f && closest < normalFov - 5, "Hit did not dim the room and push the camera in");
                Check(shooter != target || (weaponReleased && weaponLanded), $"Self-shot weapon did not settle on the floor ({dropStart:F2} to {dropEnd:F2})");
                Check(shooter != target || fallVisible, $"Self-shot weapon fall is obscured ({dropStart:F2} to {dropEnd:F2})");
                if (test != 3)
                {
                    Check(Mathf.Abs(fill.intensity - normalLight) < .001f && Mathf.Abs(RenderSettings.reflectionIntensity - normalReflection) < .001f &&
                        Mathf.Abs(view.tableCamera.fieldOfView - normalFov) < .01f,
                        "Survivor did not restore the lighting and camera");
                    Check(Vector3.Distance(view.tableCamera.transform.position, view.seats[shooter].position) < .005f,
                        "Camera did not return to the seat");
                }
                Check(actor.flash.GetComponent<MuzzleParticles>().Smoke.particleCount == 0, "Smoke did not expire naturally");
                Check(!hit.defibrillator.InContact && !hit.defibrillator.Discharging, "Paddles failed to retract");
                Debug.Log("[CinematicQA] PASS shot=" + test + " muzzle, impact, lighting, camera, floor physics and paddle contact");
            }
            view.ResetFigures();
            view.SetSeat(0);
            view.Aim(0);
            yield return new WaitForSeconds(1.85f);
            bool interrupted = false;
            view.Fire(0, 0, true, 1, null, () => interrupted = true);
            yield return new WaitForSeconds(.75f);
            Check(GameObject.Find("Pistola_soltada") != null, "Interrupted hit never released the weapon");
            view.ResetFigures();
            view.SetSeat(0);
            view.ReturnOverview();
            yield return new WaitForSeconds(.60f);
            var resetEffect = view.guille.flash.GetComponent<MuzzleParticles>();
            Check(!interrupted && GameObject.Find("Pistola_soltada") == null && !resetEffect.burstLight.enabled &&
                resetEffect.Smoke.particleCount == 0 && view.gun.gameObject.activeSelf &&
                Mathf.Abs(RenderSettings.reflectionIntensity - normalReflection) < .001f &&
                Mathf.Abs(view.tableCamera.fieldOfView - normalFov) < .01f, "Interrupting the hit left the scene in an intermediate state");
            Debug.Log("[CinematicQA] PASS interrupted shot restores the room and clears the physics prop and particles");
            Debug.Log("[CinematicQA] PASS all cinematic checks without console errors");
            UnityEditor.EditorApplication.Exit(0);
        }
    }
}
#endif
