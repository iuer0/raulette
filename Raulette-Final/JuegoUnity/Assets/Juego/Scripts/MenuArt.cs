using UnityEngine;
using UnityEngine.InputSystem;
using SemestreFinal.Menu;

namespace Lacetania.Roulette
{
    // One restrained school-paper palette shared by every menu.
    internal static class MenuArt
    {
        internal static readonly Color Paper=new Color(.89f,.84f,.72f);
        internal static readonly Color Red=new Color(.57f,.20f,.15f);
        internal static readonly Color Rule=new Color(.22f,.22f,.19f);
        private static Texture2D grain;
        private static GUIStyle masthead, folio;
        private static GUIStyle nav,navDark,arrow,note,version,versionNote,folioLeft;
        private static MenuOption[] menuOptions;
        // La fila «EN RED» (PvP, Docs/PVP.md paso 5) no es un MenuOption de la escena: se dibuja
        // aquí y avisa con NetworkRequested, para no tocar la escena generada del menú.
        private const int NetworkRow=1;
        internal static System.Action NetworkRequested;
        private static readonly MenuOption.Kind[] Kinds={MenuOption.Kind.Play,MenuOption.Kind.Custom,MenuOption.Kind.Settings,MenuOption.Kind.Credits,MenuOption.Kind.Quit};
        private static readonly string[] Names={"JUGAR","EN RED","AJUSTES","CRÉDITOS","SALIR"};
        private static Vector2 lastPointer=new Vector2(-9999,-9999);
        private static readonly float[] selectionMix=new float[5];
        internal static void Fill(Rect rect,Color color)
        {
            var previous=GUI.color;GUI.color=previous*color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=previous;
        }
        internal static void Surface(Rect screen)
        {
            Fill(screen,new Color(.026f,.029f,.027f));
            if(grain==null)
            {
                grain=new Texture2D(128,128,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat,hideFlags=HideFlags.HideAndDontSave};
                var pixels=new Color32[128*128];var rng=new System.Random(1129);
                for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(180,166,140,(byte)rng.Next(0,9));
                grain.SetPixels32(pixels);grain.Apply(false,true);
            }
            GUI.DrawTextureWithTexCoords(screen,grain,new Rect(0,0,screen.width/128,screen.height/128));
            Fill(new Rect(-548,-269,1096,1),Rule);
            Fill(new Rect(-548,300,1096,1),Rule);
        }
        internal static void Folio(string text)
        {
            folio??=new GUIStyle(GUI.skin.label){fontSize=12,alignment=TextAnchor.MiddleRight,normal={textColor=new Color(.57f,.55f,.48f)}};
            folioLeft??=new GUIStyle(folio){alignment=TextAnchor.MiddleLeft};
            GUI.Label(new Rect(215,-315,330,26),"RAULETTE / SALA DE PROFESORES",folio);
            GUI.Label(new Rect(-548,-315,500,26),text,folioLeft);
            Fill(new Rect(-548,-281,30,2),Red);
        }
        internal static void Main(Rect screen,MenuController controller,bool interactive)
        {
            // A dark left edge leaves the actual classroom visible on the right.
            for(int i=0;i<24;i++)
                Fill(new Rect(screen.x+i*28,screen.y,28,screen.height),new Color(.012f,.013f,.011f,Mathf.Lerp(.97f,0,i/23f)));
            masthead??=new GUIStyle(GUI.skin.label){fontSize=70,fontStyle=FontStyle.Bold,normal={textColor=Paper}};
            nav??=new GUIStyle(masthead){fontSize=23,fontStyle=FontStyle.Normal};
            navDark??=new GUIStyle(nav){normal={textColor=new Color(.06f,.055f,.045f)}};
            arrow??=new GUIStyle(nav){normal={textColor=Red}};
            note??=new GUIStyle(nav){fontSize=12,normal={textColor=new Color(.58f,.56f,.49f)}};
            version??=new GUIStyle(nav){fontSize=13,alignment=TextAnchor.MiddleRight,normal={textColor=Color.white}};
            versionNote??=new GUIStyle(note){normal={textColor=new Color(.17f,.15f,.11f)}};
            GUI.Label(new Rect(-548,-285,480,100),"RAULETTE",masthead);
            Fill(new Rect(-542,-190,55,3),Red);
            GUI.Label(new Rect(-540,-177,420,28),"SALA DE PROFESORES / TURNO DE GUARDIA",note);
            EnsureOptions();
            Vector2 pointer=Mouse.current!=null?MenuConnection.ScreenToCanvas(Mouse.current.position.ReadValue()):new Vector2(-9999,-9999);
            for(int i=0;i<Names.Length;i++)
            {
                var option=menuOptions[i];
                if(i==NetworkRow?NetworkRequested==null:option==null)continue;
                Rect area=Row(i);
                bool hover=interactive&&area.Contains(pointer),selected=option!=null&&controller.Selected==option;
                if(Event.current.type==EventType.Repaint)selectionMix[i]=Mathf.MoveTowards(selectionMix[i],selected||hover?1:0,Time.unscaledDeltaTime/.14f);
                if(selected || hover)
                {
                    Fill(area,new Color(Paper.r,Paper.g,Paper.b,selectionMix[i]));
                    GUI.Label(new Rect(area.x+12,area.y,28,area.height),"›",arrow);
                }
                GUI.Label(new Rect(area.x+30+6*selectionMix[i],area.y,area.width-42,area.height),Names[i],selectionMix[i]>.55f?navDark:nav);
            }
            GUI.Label(new Rect(-540,277,500,24),"DOS PROFESORES. UNA ÚLTIMA DECISIÓN.",note);
            GUI.Label(new Rect(432,-320,116,24),"v1.0.0",version);
        }
        private static void EnsureOptions()
        {
            if(menuOptions!=null && menuOptions[0]!=null)return;
            var options=Object.FindObjectsByType<MenuOption>(FindObjectsSortMode.None);menuOptions=new MenuOption[Names.Length];
            for(int i=0;i<Names.Length;i++){if(i==NetworkRow)continue;var kind=Kinds[i];menuOptions[i]=System.Array.Find(options,o=>o.OptionKind==kind);}
        }
        private static Rect Row(int i)=>new Rect(-548,-67+i*59,285,46);
        internal static void ReadInput(MenuController controller)
        {
            var mouse=Mouse.current;if(mouse==null)return;
            EnsureOptions();Vector2 point=MenuConnection.ScreenToCanvas(mouse.position.ReadValue());
            bool pressed=mouse.leftButton.wasPressedThisFrame,moved=(point-lastPointer).sqrMagnitude>.2f;
            lastPointer=point;
            if(!pressed && !moved)return;
            for(int i=0;i<Names.Length;i++)
            {
                if(i==NetworkRow)
                {
                    if(pressed && NetworkRequested!=null && Row(i).Contains(point)){NetworkRequested();return;}
                    continue;
                }
                if(Row(i).Contains(point) && menuOptions[i]!=null)
                {
                    controller.SelectOption(menuOptions[i]);
                    if(pressed)controller.Confirm(menuOptions[i]);return;
                }
            }
        }
    }
}
