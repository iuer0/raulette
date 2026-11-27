#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using SemestreFinal.Menu;

namespace Lacetania.Roulette
{
    // Exercise the real GameScreen flow and presentation coroutines. Only the
    // shuffled magazine and inventories are replaced with deterministic inputs.
    public sealed class PacingPlayModeProbe : MonoBehaviour
    {
        private GameScreen screen;
        private TableView view;
        private MatchState match;
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private T Read<T>(string name) => (T)typeof(GameScreen).GetField(name,Private).GetValue(screen);
        private object Call(string method,params object[] arguments) => typeof(GameScreen).GetMethod(method,Private).Invoke(screen,arguments);
        private bool Busy => Read<bool>("pendingGate");
        private void Check(bool condition,string message)
        {
            if(!condition)throw new Exception("[PacingQA] "+message);
        }
        private void Awake()
        {
            screen=FindFirstObjectByType<GameScreen>();view=screen.tableView;
            Application.logMessageReceived+=OnLog;
        }
        private void OnLog(string message,string trace,LogType type)
        {
            if(type!=LogType.Error && type!=LogType.Exception)return;
            Debug.Log("[PacingQA] FAILED: "+message+" "+trace);
            UnityEditor.EditorApplication.Exit(1);
        }
        private void OnDestroy() { Application.logMessageReceived-=OnLog; }
        private IEnumerator Press(Key key)
        {
            Check((bool)Call("HandleConfirmationKey",key),"Confirmation key mapping was not handled");
            yield return null;
        }
        private Vector2 ScreenPoint(float x,float y) => new Vector2(x*Screen.width/1280f,(720f-y)*Screen.height/720f);

        private WorldHotspot Target(int owner,bool self)
        {
            if(!self)return view.players[owner].GetComponent<WorldHotspot>();
            foreach(var spot in FindObjectsByType<WorldHotspot>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(spot.role==WorldHotspot.Role.SelfTarget && spot.owner==owner)return spot;
            throw new Exception("Self target missing");
        }
        private void Click(WorldHotspot hotspot) { Call("Click",hotspot); }
        private IEnumerator Until(Func<bool> condition,string name,float seconds=16)
        {
            float deadline=Time.time+seconds;
            while(!condition() && Time.time<deadline)yield return null;
            Check(condition(),"Timeout: "+name);
        }
        private IEnumerator Ready()
        {
            yield return Until(()=>!Busy && !Read<bool>("awaitingItemRead") && Time.time>=Read<float>("interactionUntil"),"ready for input");
        }
        private void Arrange(params Shell[] magazine)
        {
            match.magazine.Clear();match.magazine.AddRange(magazine);
            match.awaitingReload=match.awaitingNextRound=false;
            Call("SyncWorld");
        }
        private IEnumerator InspectItem(int index,string expected)
        {
            int count=match.players[match.currentPlayer].items.Count;
            Click(view.itemSlots[match.currentPlayer*8+index]);
            Check(Busy && !Read<bool>("awaitingItemRead"),"Item use did not lock input");
            Click(view.gun.GetComponent<WorldHotspot>());
            Check(!Read<bool>("aiming"),"Gun activated during item use");
            Check(string.IsNullOrEmpty(Read<string>("privateClue")),"Private clue revealed before item use");
            yield return Until(()=>Read<bool>("awaitingItemRead"),"private information");
            Check(Read<string>("privateClue").Contains(expected),"Wrong private result");
            yield return new WaitForSeconds(3.2f);
            Check(Read<bool>("awaitingItemRead") && Busy,"Clue was not held long enough to read");
            Click(view.gun.GetComponent<WorldHotspot>());
            Check(!Read<bool>("aiming"),"Reading screen allowed a world action");
            yield return Ready();
            Check(Vector3.Distance(view.tableCamera.transform.position,view.seats[match.currentPlayer].position)<.06f,"Item camera did not return automatically");
            Check(string.IsNullOrEmpty(Read<string>("privateClue")),"Private clue leaked into later actions");
            Check(match.players[match.currentPlayer].items.Count==count-1,"Item consumed more than once");
        }
        private IEnumerator Start()
        {
            yield return null;
            match=Read<MatchState>("state");
            Check(match!=null,"Match did not start");
            var music = (AudioSource)typeof(GameAudio).GetField("music", Private).GetValue(screen.audioManager);
            Check(music.clip == screen.audioManager.gameMusic && music.loop, "Gameplay music did not start with Piano Black");
            Check(match.players[0].items.Count==0 && match.players[1].items.Count==0,
                "First round started with items");
            CheckLifePilots();
            var roundCheck=new MatchState();
            roundCheck.StartMatch();
            roundCheck.LoadMagazine();
            Check(roundCheck.players[0].items.Count==0 && roundCheck.players[1].items.Count==0,
                "First round reload dealt items");
            roundCheck.round=2;
            roundCheck.BeginRound();
            Check(roundCheck.players[0].items.Count==2 && roundCheck.players[1].items.Count==2,
                "Second round did not deal items");
            int load=match.loadNumber;
            Call("AdvanceGate");
            Check(Read<bool>("gate") && Read<bool>("showLoadSummary"),"Initial observation skipped");
            yield return new WaitForSeconds(1);
            Call("AdvanceGate");
            Check(Read<bool>("gate") && match.loadNumber==load,"Rapid input skipped or reloaded initial charge");
            yield return Ready();
            yield return new WaitForSeconds(.5f);
            Check(Read<bool>("gate"),"Charge started without explicit acknowledgement");
            Call("AdvanceGate");yield return Ready();
            Debug.Log("[PacingQA] PASS minimum observation and explicit start");

            Arrange(Shell.Blank,Shell.Live,Shell.Blank);
            int health=match.players[0].health;
            Click(view.gun.GetComponent<WorldHotspot>());
            Click(Target(1,false));
            Check(Read<int>("pendingTarget")==-1,"Target selected before pickup finished");
            yield return Ready();
            Click(Target(1,false));
            Check(Read<int>("pendingTarget")==1 && match.magazine.Count==3,"Selection fired a shot");
            Click(Target(1,false));Call("ConfirmShot");
            Check(match.magazine.Count==3,"Rapid double click fired");
            Click(Target(0,true));
            Check(Read<int>("pendingTarget")==0 && match.magazine.Count==3,"Changing target fired a shot");
            Check(!(bool)Call("HandleConfirmationKey",Key.D) && !(bool)Call("HandleConfirmationKey",Key.A) &&
                !(bool)Call("HandleConfirmationKey",Key.Enter) && Read<int>("pendingTarget")==0 && match.magazine.Count==3,
                "Keyboard still changes target or fires");
            Check(!(bool)Call("HandleConfirmationPointer",ScreenPoint(193,384)),"Removed fire text retained a hitbox");
            Check((bool)Call("HandleConfirmationPointer",ScreenPoint(640,662)),"Bottom change-target text missed pointer input");
            yield return Ready();
            Check(Read<int>("pendingTarget")==-1 && match.players[0].health==health,"Reconsidering changed the match");
            Click(Target(0,true));
            yield return new WaitForSeconds(3.2f);
            Check(match.magazine.Count==3 && Read<int>("pendingTarget")==0,"Aimed shot fired automatically");
            Click(Target(0,true));
            Call("ConfirmShot");Click(Target(1,false));
            Check(Busy && match.magazine.Count==2,"Confirmation did not resolve exactly one shot");
            yield return new WaitForSeconds(2.5f);
            Check(Busy,"Shot aftermath ended too soon");
            yield return Ready();
            Check(!Read<bool>("gate") && match.currentPlayer==0 && match.players[0].health==health,"Self blank did not retain turn");
            Debug.Log("[PacingQA] PASS pointer-only shot, bottom change-target, removed keyboard/hitbox, no duplicate shot and self-blank aftermath");

            match.players[0].items.Clear();
            match.players[0].items.AddRange(new[]{ItemKind.Lupa,ItemKind.Telefono,ItemKind.Bebida});
            Arrange(Shell.Live,Shell.Blank,Shell.Live);
            yield return InspectItem(0,"REAL");
            yield return InspectItem(0,"bala número");
            float usedAt=Time.time;
            Click(view.itemSlots[0]);
            Click(view.itemSlots[0]);
            Check(match.magazine.Count==2 && Busy,"Beverage resolved twice or did not lock input");
            yield return Ready();
            Check(Time.time-usedAt>=3.3f && match.players[0].items.Count==0,"Item consequence was skipped");
            Debug.Log("[PacingQA] PASS timed magnifier/phone clues, automatic camera return and paced item result");

            for (int sample=0;sample<300;sample++)
            {
                roundCheck.players[0].items.Clear();roundCheck.players[1].items.Clear();
                roundCheck.LoadMagazine();
                Check(!roundCheck.players[0].items.Contains(ItemKind.Adrenalina) &&
                    !roundCheck.players[1].items.Contains(ItemKind.Adrenalina),"Retired syringe was dealt");
            }
            Debug.Log("[PacingQA] PASS no adrenaline in 300 reloads");

            match.players[0].items.Add(ItemKind.Bebida);
            Arrange(Shell.Live,Shell.Blank);
            Click(view.itemSlots[0]);
            Check(match.awaitingReload && Busy && match.magazine.Count==1,"Last live ejection did not end charge");
            Call("AdvanceGate");
            Check(match.loadNumber==load,"Reload interrupted an item consequence");
            yield return Ready();
            Check(match.loadNumber==load+1 && Read<bool>("gate") && Read<bool>("showLoadSummary") && match.magazine.Contains(Shell.Live),
                "Leftover blanks did not automatically become a new charge");
            int reloaded=match.loadNumber;
            yield return new WaitForSeconds(.25f);
            Check(Read<bool>("gate") && match.loadNumber==reloaded,"Reload repeated or skipped observation");
            Call("AdvanceGate");yield return Ready();
            Debug.Log("[PacingQA] PASS last-live beverage automatically discards blanks, reloads once and presents charge");

            match.currentPlayer=1;
            match.players[0].health=2;match.players[1].health=2;
            Arrange(Shell.Live,Shell.Blank,Shell.Live);
            Click(view.gun.GetComponent<WorldHotspot>());yield return Ready();
            Click(Target(1,true));yield return new WaitForSeconds(.8f);
            Check(Mathf.Abs(view.raul.frame-45)<.1f && match.magazine.Count==3 && !view.raul.flash.gameObject.activeSelf,
                "Raul preview fired or lost its held pose");
            Quaternion selfAim = view.raul.animatedGun.rotation;
            Quaternion cameraAim = view.tableCamera.transform.rotation;
            float movement = 0;
            for (float elapsed = 0; elapsed < .3f; elapsed += Time.deltaTime)
            {
                movement = Mathf.Max(movement, Quaternion.Angle(selfAim, view.raul.animatedGun.rotation));
                yield return null;
            }
            Check(movement > .1f && movement < 3f && Quaternion.Angle(cameraAim, view.tableCamera.transform.rotation) < .01f,
                "Self-aim tremor is missing, excessive or moving the camera");
            Click(Target(0,false));yield return new WaitForSeconds(.8f);
            Quaternion rivalAim = view.raul.animatedGun.rotation;
            yield return new WaitForSeconds(.20f);
            Check(Quaternion.Angle(rivalAim, view.raul.animatedGun.rotation) < .01f, "Tremor carried over to rival aim");
            Call("ConfirmShot");Call("ConfirmShot");
            Check(Busy && match.magazine.Count==2 && match.players[0].health==1,"Raul confirmation resolved incorrectly");
            yield return Ready();
            Check(Read<bool>("gate") && match.currentPlayer==0 && string.IsNullOrEmpty(Read<string>("privateClue")),"Turn handoff or privacy incorrect");
            Call("AdvanceGate");yield return Ready();
            Debug.Log("[PacingQA] PASS Raul self/enemy preview, live shot and delayed handoff");

            // Keyboard A must reload a surviving last-live shot without a
            // separate click, while preserving the ordinary turn transition.
            match.players[0].health=2;match.players[1].health=2;
            Arrange(Shell.Live,Shell.Blank,Shell.Blank);
            Click(view.gun.GetComponent<WorldHotspot>());yield return Ready();
            Click(Target(1,false));yield return new WaitForSeconds(.8f);
            int beforeLoad=match.loadNumber;
            Click(Target(1,false));
            Check(Busy && match.awaitingReload && match.magazine.Count==2,"A did not confirm last live shot");
            yield return Ready();
            Check(match.loadNumber==beforeLoad+1 && Read<bool>("showLoadSummary") && match.currentPlayer==1 && match.players[1].health==1,
                "Last live shot failed to reload automatically or lost its result");
            Call("AdvanceGate");yield return Ready();
            Debug.Log("[PacingQA] PASS A confirms last live shot; automatic reload after damage and aftermath");

            match.currentPlayer = 1;
            match.players[1].health = 1;
            Arrange(Shell.Live, Shell.Blank);
            Click(view.gun.GetComponent<WorldHotspot>()); yield return Ready();
            Click(Target(1, true)); yield return new WaitForSeconds(.8f); Call("ConfirmShot");
            yield return Ready();
            Check(match.awaitingNextRound && view.raul.gameObject.activeInHierarchy &&
                view.raul.GetComponent<PlayerHitEffect>().Collapsed && !FirstPersonArmsVisible(),
                "Round end replaced the fallen player with first-person arms");
            CaptureFinale("Raulette_Fin_Ronda.png");
            Call("AdvanceGate"); yield return Ready();
            Vector3 gunInView = view.tableCamera.WorldToViewportPoint(view.gun.position);
            Check(!match.awaitingNextRound && !FirstPersonArmsVisible() && gunInView.z > 0 &&
                Mathf.Abs(gunInView.x - .5f) < .15f && Mathf.Abs(gunInView.y - .5f) < .15f,
                "Round reload exposed the arm meshes or framed the gun's pickup position");
            CaptureFinale("Raulette_Recarga.png");
            Call("AdvanceGate"); yield return new WaitForSeconds(.7f);
            Check(view.firstPersonRaulArms.gameObject.activeInHierarchy && !view.firstPersonArms.gameObject.activeInHierarchy,
                "Raúl's first-person arms did not return at his seat");
            Debug.Log("[PacingQA] PASS round-end full body, reload frame and seated arms");

            // The final shot must finish its presentation before credits start.
            match.currentPlayer=0;match.players[1].roundWins=1;match.players[0].health=1;
            Arrange(Shell.Live,Shell.Blank);
            Click(view.gun.GetComponent<WorldHotspot>());yield return Ready();
            Click(Target(0,true));yield return new WaitForSeconds(.8f);Call("ConfirmShot");
            Check(match.MatchOver && Busy,"Victory bypassed its shot presentation");
            Call("AdvanceGate");
            yield return Ready();
            Check(match.winner==1 && !Busy && Read<bool>("gate"),"Victory did not become available after aftermath");
            var finale = Read<MatchFinale>("finale");
            Check(finale != null && view.players[0].gameObject.activeInHierarchy, "Self-defeated player is hidden from finale");
            yield return new WaitForSecondsRealtime(1.5f);
            Check(music.clip == screen.audioManager.endingMusic && !music.loop, "Finale music did not switch to Liquid Smooth");
            CaptureFinale("Final_Guille.png");
            Call("NewMatch");
            Check(!match.MatchOver && Read<MatchFinale>("finale") == null && music.clip == screen.audioManager.gameMusic && music.loop &&
                GameObject.Find("Pistola_soltada") == null,
                "Replay did not restore gameplay and Piano Black");
            foreach (var token in view.lifeTokens)
                Check(!token.GetComponent<LifePilot>().brokenGlass.activeSelf, "Replaying retained a cracked lens");
            Debug.Log("[PacingQA] PASS fatal self-shot, Liquid Smooth and replay with Piano Black and no leftover weapon");

            match.winner = 0;
            Call("BeginFinale");
            finale = Read<MatchFinale>("finale");
            yield return new WaitForSecondsRealtime(1.5f);
            Check(view.raul.gameObject.activeInHierarchy && finale != null, "Raúl is missing from the finale");
            CaptureFinale("Final_Raul.png");
            Debug.Log("[PacingQA] PASS Raúl finale after replay");

            DontDestroyOnLoad(gameObject);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = FindFirstObjectByType<MenuController>();
            var menuConnection = FindFirstObjectByType<MenuConnection>();
            Check(GameObject.Find("Titulo_Cartulina").GetComponent<TMPro.TMP_Text>().text == "Raulette" &&
                GameObject.Find("Aula_PantallaProyector_Hora").GetComponent<TMPro.TMP_Text>().text.StartsWith("Raulette\n") &&
                GameObject.Find("Letra_04_Caida") == null, "Menu branding was not updated");
            var menuCamera = Camera.main;
            CaptureFinale("Raulette_Menu.png", menuCamera);
            var menuPose = new Pose(menuCamera.transform.position, menuCamera.transform.rotation);
            var classroom = new Vector3(-.4f, 1.65f, 3.2f);
            menuCamera.transform.SetPositionAndRotation(classroom, Quaternion.LookRotation(new Vector3(3, 1.5f, 13.9f) - classroom));
            CaptureFinale("Raulette_Proyector.png", menuCamera);
            menuCamera.transform.SetPositionAndRotation(menuPose.position, menuPose.rotation);
            var page = typeof(MenuConnection).GetField("page", Private);
            var options = FindObjectsByType<MenuOption>(FindObjectsSortMode.None);
            var creditsOption = Array.Find(options, option => option.OptionKind == MenuOption.Kind.Credits);
            var credits = (MenuCredits)typeof(MenuConnection).GetField("credits", Private).GetValue(menuConnection);
            var creditsMusic = (AudioSource)typeof(MenuConnection).GetField("creditsSource", Private).GetValue(menuConnection);
            var menuMusic = (AudioSource)typeof(MenuConnection).GetField("source", Private).GetValue(menuConnection);
            Check(creditsOption != null && (MenuOption.Kind)page.GetValue(menuConnection) == MenuOption.Kind.Custom && !credits.Visible,
                "Credits appear before selecting the menu option");
            menu.Confirm(creditsOption);
            Check(menu.IsAtDestination && (MenuOption.Kind)page.GetValue(menuConnection) == MenuOption.Kind.Credits,
                "Credits menu did not open");
            Check(menu.IsCameraMoving && !credits.Visible, "Credits covered the folio zoom");
            yield return new WaitForSecondsRealtime(1.55f);
            Check(!menu.IsCameraMoving && credits.Visible && credits.Showing && creditsMusic.clip.name == "Dystopia",
                "Folio zoom did not lead into the Dystopia cinematic");
            var newHome=FindFirstObjectByType<MenuCameraRig>().HomePose;
            Check(Vector3.Distance(Camera.main.transform.position,newHome.position+newHome.rotation*Vector3.forward*.16f)<.07f,
                "Credits camera left the new classroom background");
            yield return new WaitForSecondsRealtime(.65f);
            Check(menuMusic.volume < .01f && Mathf.Abs(creditsMusic.volume - GamePreferences.Music * .30f) < .02f,
                "Credits did not crossfade the menu music");
            menu.ReturnHome();
            yield return new WaitForSecondsRealtime(1.15f);
            Check((MenuOption.Kind)page.GetValue(menuConnection) == MenuOption.Kind.Custom && !credits.Visible && creditsMusic.volume == 0,
                "Credits stayed open after returning to menu");
            Debug.Log("[PacingQA] PASS credits transition, Dystopia crossfade and return to menu");

            var settingsOption = Array.Find(options, option => option.OptionKind == MenuOption.Kind.Settings);
            var opacity = typeof(MenuConnection).GetField("settingsOpacity", Private);
            menu.Confirm(settingsOption);
            Check(menu.IsCameraMoving && (float)opacity.GetValue(menuConnection) == 0, "Settings covered the camera move");
            yield return new WaitForSecondsRealtime(1.65f);
            Check(!menu.IsCameraMoving && (MenuOption.Kind)page.GetValue(menuConnection) == MenuOption.Kind.Settings,
                "Settings did not open after the camera move");
            Check((float)opacity.GetValue(menuConnection) > .95f, "Settings did not finish fading in");
            CheckSettings(menuConnection);
            Debug.Log("[PacingQA] PASS independent settings drag, fullscreen preference and back hitbox");
            menu.ReturnHome();
            yield return new WaitForSecondsRealtime(1.15f);
            var playOption = Array.Find(options, option => option.OptionKind == MenuOption.Kind.Play);
            menu.Confirm(playOption);
            var selection = menuConnection.Selection;
            Check(selection.Visible && selection.Player == 0 && menu.InputBlocked && !menu.IsAtDestination,
                "Play did not open character selection before the door shot");
            yield return new WaitForSecondsRealtime(.3f);
            selection.Select(0);
            Check(selection.Confirm() && selection.Player == 1 && !selection.CanChoose(0),
                "Player 1 did not reserve the chosen character");
            yield return new WaitForSecondsRealtime(.3f);
            selection.Select(1);
            Check(selection.Confirm() && !selection.Visible, "Player 2 did not confirm a distinct character");
            if (menuConnection.Tutorial.Visible)
            {
                yield return new WaitForSecondsRealtime(.3f);
                menuConnection.Tutorial.ReadPointer(new Vector2(-390,230));
                Check(!menuConnection.Tutorial.Visible,"Tutorial skip failed");
            }
            Check(menu.IsCameraMoving && SceneManager.GetActiveScene().name == "MainMenu", "Play skipped the door shot");
            yield return Until(() => !menu.IsCameraMoving, "door close-up", 3f);
            Check(SceneManager.GetActiveScene().name == "MainMenu" &&
                Vector3.Distance(menuCamera.transform.position,newHome.position+newHome.rotation*Vector3.forward*.16f)<.06f,
                "Menu transition left the classroom backdrop");
            CaptureFinale("Raulette_Puerta.png", menuCamera);
            yield return Until(() => SceneManager.GetActiveScene().name == "Juego", "game after door", 4f);
            yield return null;
            var enteredScreen=FindFirstObjectByType<GameScreen>();
            yield return Until(()=>!enteredScreen.EntranceRunning,"classroom walk and sit",24f);
            typeof(GameScreen).GetMethod("NewMatch",Private).Invoke(enteredScreen,null);
            Check(!enteredScreen.EntranceRunning,"Replay repeated the classroom walk");
            Debug.Log("[PacingQA] PASS classroom entrance after menu, no entrance on replay");
            UnityEditor.EditorApplication.Exit(0);
        }

        private void CheckLifePilots()
        {
            var first = view.lifeTokens[0].GetComponent<LifePilot>();
            var second = view.lifeTokens[1].GetComponent<LifePilot>();
            var spare = view.lifeTokens[2].GetComponent<LifePilot>();
            Check(first.lens.sharedMaterial == first.lit && second.lens.sharedMaterial == second.lit &&
                !spare.brokenGlass.activeSelf && spare.lens.sharedMaterial == spare.unlit, "Initial life pilots are wrong");
            var camera = view.tableCamera;
            var oldPose = new Pose(camera.transform.position, camera.transform.rotation);
            var center = view.lifeBars[0].position;
            var eye = center + new Vector3(.21f, .23f, 0);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(center - eye));
            int health = match.players[0].health;
            match.players[0].health = health - 1;
            view.RefreshHealth(match);
            Check(second.lens.sharedMaterial == second.unlit && second.brokenGlass.activeSelf &&
                first.lens.sharedMaterial == first.lit && !first.brokenGlass.activeSelf, "A lost life did not crack and switch off its lens");
            CaptureFinale("Vida_Apagada_Rota.png");
            match.players[0].health = health;
            view.RefreshHealth(match);
            Check(second.lens.sharedMaterial == second.lit && second.brokenGlass.activeSelf, "Healing replaced the cracked lens or kept it dark");
            CaptureFinale("Vida_Encendida_Rota.png");
            camera.transform.SetPositionAndRotation(oldPose.position, oldPose.rotation);
            view.ResetLifeIndicators();
            view.RefreshHealth(match);
            Debug.Log("[PacingQA] PASS life pilot cracks on loss, turns back on when healed, and unused lenses stay intact");
        }

        private void CheckSettings(MenuConnection menuConnection)
        {
            const string musicKey = "UltimaBala_Musica", effectsKey = "UltimaBala_Efectos", displayKey = "UltimaBala_PantallaCompleta";
            float oldMusic = PlayerPrefs.GetFloat(musicKey, -1), oldEffects = PlayerPrefs.GetFloat(effectsKey, -1);
            int oldDisplay = PlayerPrefs.GetInt(displayKey, -1);
            var settings = (MenuSettings)typeof(MenuConnection).GetField("settings", Private).GetValue(menuConnection);
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Vector2 Pointer(float x, float y) => MenuConnection.ScreenToCanvas(new Vector2(Screen.width * .5f + x * scale,
                Screen.height * .5f - y * scale));
            try
            {
                float initialEffects = GamePreferences.Effects;
                settings.ReadPointer(Pointer(-430, -65), true, true);
                settings.ReadPointer(Pointer(307.5f, -105), true, true);
                Check(Mathf.Abs(GamePreferences.Music - .5f) < .002f && GamePreferences.Effects == initialEffects, "Music slider changed effects");
                settings.ReadPointer(Pointer(-560, -110), false, true);
                settings.ReadPointer(Pointer(-560, -110), false, false);
                Check(GamePreferences.Music == 0, "Drag was lost outside the music slider");
                settings.ReadPointer(Pointer(363.75f, -47), true, true);
                Check(Mathf.Abs(GamePreferences.Effects - .75f) < .002f && GamePreferences.Music == 0, "Effects slider changed music");
                bool fullscreen = GamePreferences.Fullscreen;
                settings.ReadPointer(Pointer(-430, -110), true, true);
                settings.ReadPointer(Pointer(278, -105), true, true);
                Check(GamePreferences.Fullscreen != fullscreen, "Fullscreen control did not change preference");
                Check(settings.ReadPointer(Pointer(-439, 266), true, true), "Settings back hitbox failed");
            }
            finally
            {
                if (oldMusic < 0) PlayerPrefs.DeleteKey(musicKey); else PlayerPrefs.SetFloat(musicKey, oldMusic);
                if (oldEffects < 0) PlayerPrefs.DeleteKey(effectsKey); else PlayerPrefs.SetFloat(effectsKey, oldEffects);
                if (oldDisplay < 0) PlayerPrefs.DeleteKey(displayKey); else PlayerPrefs.SetInt(displayKey, oldDisplay);
                PlayerPrefs.Save();
            }
        }

        private bool FirstPersonArmsVisible() => view.firstPersonArms.gameObject.activeInHierarchy ||
            view.firstPersonRaulArms.gameObject.activeInHierarchy;

        private void CaptureFinale(string fileName, Camera camera = null)
        {
            if (camera == null) camera = view.tableCamera;
            var target = new RenderTexture(1280, 720, 24);
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            string captures = Path.GetFullPath(Path.Combine(Application.dataPath, "../../CapturasQA"));
            Directory.CreateDirectory(captures);
            File.WriteAllBytes(Path.Combine(captures, fileName), image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = previous;
            Destroy(image);
            Destroy(target);
        }
    }
}
#endif
