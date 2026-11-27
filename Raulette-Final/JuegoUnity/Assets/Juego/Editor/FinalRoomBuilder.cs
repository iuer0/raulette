using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TMPro;
using Lacetania.Roulette;
namespace Lacetania.Editor
{
    internal static class FinalRoomBuilder
    {
        private const string Folder="Assets/Juego/Materials/FinalRoom";
        private static Transform root;
        private static Material wall,red,metal,wood,black,paper,blue,glass,screen;
        private static Material Mat(string name,Color color,float smooth=.08f,float emission=0)
        {
            string path=Folder+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            mat.color=color;mat.SetFloat("_Smoothness",smooth);mat.SetFloat("_Metallic",name.Contains("Metal")?.55f:0);
            if(emission>0){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",color*emission);}
            return mat;
        }
        private static GameObject Box(string name,Vector3 at,Vector3 size,Material mat,Transform parent=null)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent??root,true);
            go.transform.position=at;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=mat;return go;
        }
        private static GameObject Cylinder(string name,Vector3 at,Vector3 size,Material mat,Transform parent=null)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent??root,true);
            go.transform.position=at;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=mat;return go;
        }
        private static void Label(string text,Vector3 at,Vector3 facing,float width=.4f,float height=.2f,Color? color=null)
        {
            var go=new GameObject("Rotulo_"+text);go.transform.SetParent(root,true);go.transform.SetPositionAndRotation(at,Quaternion.LookRotation(facing));
            var label=go.AddComponent<TextMeshPro>();label.font=TMP_Settings.defaultFontAsset;label.text=text;
            label.fontSize=1.6f;label.alignment=TextAlignmentOptions.Center;label.color=color??new Color(.13f,.13f,.11f);
            label.rectTransform.sizeDelta=new Vector2(width,height);label.textWrappingMode=TextWrappingModes.Normal;
        }
        public static void Configure()
        {
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var stage=GameObject.Find("Aula_Profesores_Referencia").transform;
            VisibilityVideoSetup.ConfigureRoom(stage,Vector3.zero);
            if(stage.Find("Sala_Profesores_Definitiva")!=null)
            {root=stage.Find("Sala_Profesores_Definitiva");PolishRack();return;}
            foreach(var name in new[]{"Arquitectura","Mobiliario","Exterior_Noche"})
            {var old=stage.Find(name);if(old!=null)old.gameObject.SetActive(false);}
            root=new GameObject("Sala_Profesores_Definitiva").transform;root.SetParent(stage,true);
            wall=Mat("Pared_Gris_Envejecida",new Color(.48f,.47f,.41f));
            red=Mat("Zocalo_Granate",new Color(.20f,.047f,.037f));
            metal=Mat("Metal_Pintado",new Color(.13f,.15f,.15f),.22f);
            black=Mat("Plastico_Equipos",new Color(.025f,.031f,.031f));
            wood=Mat("Encimera_Profesor",new Color(.32f,.22f,.13f));paper=Mat("Papel_Viejo",new Color(.61f,.57f,.43f));
            blue=Mat("Taquillas_Azul",new Color(.048f,.075f,.17f));
            glass=Mat("Cristal_Noche",new Color(.035f,.065f,.082f),.36f,.12f);
            screen=Mat("Pantallas_Atenuadas",new Color(.075f,.14f,.18f),.08f,.75f);
            var floor=Mat("Terrazo_Gris",new Color(.40f,.41f,.39f));Texture(floor,"Terrazo",.24f);
            Texture(wall,"Pared",.075f);
            Box("Suelo_Terrazo",new Vector3(0,-.045f,-3.1f),new Vector3(5.15f,.09f,10.8f),floor);
            var roof=Mat("Paneles_Techo",new Color(.42f,.42f,.38f));
            Box("Techo",new Vector3(0,2.77f,-3.1f),new Vector3(5.15f,.12f,10.8f),roof);
            for(float z=-8.3f;z<2.4f;z+=.72f)Box("Junta_Techo",new Vector3(0,2.704f,z),new Vector3(5.1f,.007f,.009f),metal);
            for(float x=-2.5f;x<2.6f;x+=.64f)Box("Junta_Longitudinal",new Vector3(x,2.704f,-3.1f),new Vector3(.007f,.007f,10.8f),metal);
            Box("Pared_Derecha",new Vector3(2.57f,1.36f,-3.1f),new Vector3(.12f,2.72f,10.8f),wall);
            Box("Franja_Derecha",new Vector3(2.499f,.56f,-3.1f),new Vector3(.018f,1.12f,10.8f),red);
            Box("Pared_Izquierda",new Vector3(-2.57f,1.36f,-5.0f),new Vector3(.12f,2.72f,7.0f),wall);
            Box("Franja_Izquierda",new Vector3(-2.499f,.56f,-3.1f),new Vector3(.018f,1.12f,10.8f),red);
            Box("Antepecho_Ventanas",new Vector3(-2.57f,.58f,.4f),new Vector3(.12f,1.16f,3.9f),wall);
            Box("Dintel_Ventanas",new Vector3(-2.57f,2.53f,.4f),new Vector3(.12f,.46f,3.9f),wall);
            Box("Pared_Fondo_Baja",new Vector3(0,.58f,2.3f),new Vector3(5.15f,1.16f,.12f),red);
            Box("Pared_Fondo_Dintel",new Vector3(0,2.53f,2.3f),new Vector3(5.15f,.46f,.12f),wall);
            Box("Fondo_Jamba_L",new Vector3(-2.27f,1.72f,2.3f),new Vector3(.58f,1.15f,.12f),wall);
            Box("Fondo_Jamba_R",new Vector3(2.27f,1.72f,2.3f),new Vector3(.58f,1.15f,.12f),wall);
            for(int pane=0;pane<3;pane++)Window(new Vector3((pane-1)*1.28f,1.72f,2.24f),false);
            for(int pane=0;pane<3;pane++)Window(new Vector3(-2.50f,1.72f,-.95f+pane*1.28f),true);
            Box("Pared_Entrada_A",new Vector3(-.83f,1.35f,-8.48f),new Vector3(3.45f,2.7f,.12f),wall);
            Box("Pared_Entrada_B",new Vector3(2.27f,1.35f,-8.48f),new Vector3(.57f,2.7f,.12f),wall);
            Box("Dintel_Puerta",new Vector3(1.45f,2.43f,-8.48f),new Vector3(1.06f,.54f,.12f),wall);
            Box("Puerta_Profesores",new Vector3(1.45f,1.07f,-8.47f),new Vector3(.99f,2.14f,.06f),Mat("Puerta_Marfil",new Color(.40f,.38f,.30f)));
            Box("Cristal_Puerta",new Vector3(1.45f,1.48f,-8.432f),new Vector3(.24f,.55f,.015f),glass);
            Box("Manilla_Puerta",new Vector3(1.09f,1.0f,-8.38f),new Vector3(.12f,.024f,.04f),metal);
            var exit=Mat("Salida",new Color(.05f,.31f,.12f),.1f,1.5f);
            Box("Salida_Rotulo",new Vector3(1.45f,2.36f,-8.39f),new Vector3(.48f,.16f,.02f),exit);
            Label("SORTIDA",new Vector3(1.45f,2.36f,-8.37f),Vector3.back,.44f,.14f,new Color(.50f,.65f,.49f));
            Counter(-2.08f,-3.15f,5.6f);Counter(2.08f,-2.8f,5.0f);
            foreach(float z in new[]{-5.1f,-3.95f,-2.8f,-1.65f})Computer(-2.14f,z,false);
            foreach(float z in new[]{-4.25f,-2.95f,-1.65f,-.35f})Computer(2.14f,z,true);
            Lockers(new Vector3(2.13f,0,-5.8f));
            Box("Armario_Alto",new Vector3(-2.1f,1.05f,-7.25f),new Vector3(.72f,2.1f,1.15f),metal);
            for(int i=0;i<4;i++)Box("Caja_Archivo",new Vector3(-2.13f+(i%2)*.05f,2.19f+(i/2)*.13f,-7.55f+(i%2)*.49f),new Vector3(.60f,.13f,.43f),paper);
            Appliance("Impresora",new Vector3(-1.9f,.81f,-6.35f),new Vector3(.51f,.25f,.40f));
            Appliance("Microondas",new Vector3(2.06f,.89f,-3.5f),new Vector3(.40f,.30f,.39f));
            Appliance("Cafetera",new Vector3(2.13f,.99f,-3.98f),new Vector3(.28f,.35f,.26f));
            var water=Mat("Botellas_Agua",new Color(.035f,.085f,.20f),.28f);
            for(int i=0;i<6;i++)
            {
                Vector3 at=new Vector3(1.84f+(i%2)*.21f,.20f+(i/2)*.27f,-4.85f);
                Cylinder("Garrafa_Agua",at,new Vector3(.19f,.12f,.19f),water);
                Cylinder("Tapon_Azul",at+Vector3.up*.14f,new Vector3(.055f,.025f,.055f),blue);
            }
            Box("Dispensador",new Vector3(.72f,.45f,-7.98f),new Vector3(.31f,.90f,.32f),wall);
            Cylinder("Agua_Dispensador",new Vector3(.72f,1.11f,-7.98f),new Vector3(.28f,.20f,.28f),water);
            for(int i=0;i<2;i++)Cylinder("Papelera",new Vector3(i==0?-1.27f:1.27f,.20f,-3.1f-i*1.5f),new Vector3(.28f,.20f,.28f),black);
            Noticeboard(new Vector3(-2.47f,1.70f,-3.2f),false);
            Noticeboard(new Vector3(2.47f,1.74f,-1.8f),true);
            Rack(new Vector3(1.96f,0,-7.10f));
            PolishRack();
            Debug.Log("[FinalRoom] Sala reconstruida: ventanas/persianas, encimeras, 8 PCs, taquillas, armarios, agua, impresora, microondas, café y rack; mesa de juego conservada.");
        }
        private static void Texture(Material mat,string name,float strength)
        {
            string path=Folder+"/"+name+".asset";var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture==null)
            {
                texture=new Texture2D(64,64,TextureFormat.RGB24,true){name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat};
                var random=new System.Random(1144);var colors=new Color[4096];
                for(int i=0;i<colors.Length;i++){float value=.78f+(float)random.NextDouble()*strength;colors[i]=new Color(value,value*.99f,value*.96f);}
                texture.SetPixels(colors);texture.Apply(true);AssetDatabase.CreateAsset(texture,path);
            }
            mat.mainTexture=texture;mat.mainTextureScale=Vector2.one*8;EditorUtility.SetDirty(mat);
        }
        private static void Window(Vector3 at,bool side)
        {
            Vector3 size=side?new Vector3(.035f,1.08f,1.24f):new Vector3(1.24f,1.08f,.035f);
            Box("Cristal_Ventana",at,size,glass);
            Box("Marco_Vertical",at+(side?Vector3.forward:Vector3.right)*.62f,side?new Vector3(.06f,1.15f,.045f):new Vector3(.045f,1.15f,.06f),metal);
            for(int j=0;j<2;j++)Box("Marco_Horizontal",at+Vector3.up*(j==0?-.54f:.54f),side?new Vector3(.065f,.045f,1.28f):new Vector3(1.28f,.045f,.065f),metal);
            for(int j=0;j<5;j++)Box("Persiana_Parcial",at+Vector3.up*(.49f-j*.045f),side?new Vector3(.07f,.03f,1.20f):new Vector3(1.20f,.03f,.07f),wall);
            Box("Sombra_Exterior",at+(side?Vector3.left:Vector3.forward)*.22f,side?new Vector3(.06f,1.1f,1.2f):new Vector3(1.2f,1.1f,.06f),black);
        }
        private static void Counter(float x,float z,float length)
        {
            Box("Encimera_Lateral",new Vector3(x,.78f,z),new Vector3(.74f,.06f,length),wood);
            for(int i=0;i<3;i++)Box("Pata_Mesa",new Vector3(x,.38f,z+(i-1)*(length*.42f)),new Vector3(.045f,.76f,.045f),metal);
            Box("Canaleta_Cables",new Vector3(Mathf.Sign(x)*2.46f,1.16f,z),new Vector3(.045f,.065f,length),wall);
        }
        private static void Computer(float x,float z,bool right)
        {
            float direction=right?-1:1;
            Box("Monitor_Carcasa",new Vector3(x,1.075f,z),new Vector3(.07f,.31f,.46f),black);
            Box("Monitor_Pantalla",new Vector3(x+direction*.04f,1.078f,z),new Vector3(.008f,.255f,.405f),screen);
            Box("Peana_PC",new Vector3(x,.82f,z),new Vector3(.21f,.024f,.29f),black);
            Box("Pie_PC",new Vector3(x,.89f,z),new Vector3(.035f,.13f,.035f),metal);
            Box("Teclado",new Vector3(x+direction*.20f,.825f,z),new Vector3(.115f,.017f,.34f),black);
            Box("Torre_PC",new Vector3(x,.99f,z+.36f),new Vector3(.24f,.35f,.14f),black);
            Vector3 seat=new Vector3(x+direction*.84f,.46f,z);
            Box("Asiento_Oficina",seat,new Vector3(.42f,.065f,.42f),black);
            Box("Respaldo_Oficina",seat+new Vector3(direction*.18f,.29f,0),new Vector3(.07f,.52f,.43f),black);
            Cylinder("Piston_Silla",seat-Vector3.up*.23f,new Vector3(.05f,.20f,.05f),metal);
            Box("Base_Silla_X",seat-Vector3.up*.39f,new Vector3(.52f,.03f,.045f),black);
            Box("Base_Silla_Z",seat-Vector3.up*.39f,new Vector3(.045f,.03f,.52f),black);
        }
        private static void Lockers(Vector3 at)
        {
            Box("Taquillas_Estructura",at+Vector3.up*1.05f,new Vector3(.64f,2.1f,1.8f),wall);
            for(int row=0;row<4;row++)for(int col=0;col<4;col++)
            {
                Vector3 pos=at+new Vector3(-.331f,.29f+row*.49f,-.68f+col*.45f);
                Box("Puerta_Taquilla",pos,new Vector3(.025f,.46f,.42f),blue);
                Box("Tirador",pos+new Vector3(-.02f,.01f,.13f),new Vector3(.025f,.052f,.017f),metal);
                Box("Etiqueta_Archivo",pos+new Vector3(-.016f,.11f,0),new Vector3(.008f,.035f,.09f),paper);
            }
            for(int i=0;i<3;i++)Box("Cajas_Taquillas",at+new Vector3(0,2.18f+i%2*.09f,(i-1)*.51f),new Vector3(.53f,.16f,.46f),paper);
        }
        private static void Appliance(string name,Vector3 at,Vector3 size)
        {
            Box(name,at,size,wall);float direction=at.x<0?1:-1;
            Box(name+"_Frontal",at+Vector3.right*(direction*(size.x*.5f+.004f)),new Vector3(.012f,size.y*.67f,size.z*.78f),black);
        }
        private static void Noticeboard(Vector3 at,bool right)
        {
            Box("Tablon_Corcho",at,new Vector3(.035f,.89f,1.64f),wood);
            for(int i=0;i<9;i++)
            {
                Vector3 pos=at+new Vector3(right?-.025f:.025f,(i/3-1)*.26f,(i%3-1)*.48f);
                Box("Aviso_Profesor",pos,new Vector3(.005f,.23f,.36f),paper);
            }
        }
        private static void Rack(Vector3 at)
        {
            var group=new GameObject("Rack_Servidores_Definitivo").transform;group.SetParent(root,true);
            Box("Rack_Fondo",at+new Vector3(0,1.10f,-.24f),new Vector3(.72f,2.2f,.04f),black,group);
            foreach(float x in new[]{-.38f,.38f})Box("Rack_Montante",at+new Vector3(x,1.10f,0),new Vector3(.045f,2.2f,.53f),metal,group);
            foreach(float y in new[]{.03f,2.19f})Box("Rack_Travesano",at+new Vector3(0,y,0),new Vector3(.80f,.06f,.53f),metal,group);
            var ledMat=Mat("LED_Rack",new Color(.10f,.30f,.12f),.1f,2);var leds=new List<Renderer>();
            for(int row=0;row<13;row++)
            {
                float y=.38f+row*.13f;
                Box("Switch_"+row,at+new Vector3(0,y,.05f),new Vector3(.68f,.095f,.33f),row%3==0?wall:metal,group);
                for(int port=0;port<12;port++)
                    Box("Puerto_RJ45",at+new Vector3(-.285f+port*.048f,y,.223f),new Vector3(.027f,.025f,.007f),black,group);
                for(int led=0;led<3;led++)leds.Add(Box("LED_Actividad",at+new Vector3(-.29f+led*.055f,y+.028f,.232f),new Vector3(.014f,.009f,.008f),ledMat,group).GetComponent<Renderer>());
            }
            var cableMats=new[]{Mat("Cable_Rojo",new Color(.29f,.06f,.05f)),Mat("Cable_Azul",new Color(.08f,.09f,.21f)),Mat("Cable_Amarillo",new Color(.31f,.24f,.06f)),Mat("Cable_Verde",new Color(.04f,.19f,.10f))};
            for(int i=0;i<32;i++)
            {
                var wire=new GameObject("Latiguillo_"+i);wire.transform.SetParent(group,false);var line=wire.AddComponent<LineRenderer>();
                line.useWorldSpace=false;line.positionCount=6;line.widthMultiplier=.008f;line.sharedMaterial=cableMats[i%4];
                float x=-.29f+(i%12)*.048f,y=.45f+(i%12)*.13f;
                for(int p=0;p<6;p++)
                {
                    float t=p/5f;
                    line.SetPosition(p,at+new Vector3(Mathf.Lerp(x,i%2==0?-.30f:.30f,t),y-Mathf.Sin(t*Mathf.PI)*(.15f+i%4*.06f)-t*.1f,.24f+Mathf.Sin(t*Mathf.PI)*.028f));
                }
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
            }
            var glow=new GameObject("Reflejo_LED");glow.transform.SetParent(group,true);glow.transform.position=at+new Vector3(0,1.3f,.42f);
            var light=glow.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(.10f,.43f,.21f);light.range=1.5f;light.intensity=.12f;light.shadows=LightShadows.None;
            var sparkGo=new GameObject("Chispas_Ocasionales");sparkGo.transform.SetParent(group,true);sparkGo.transform.position=at+new Vector3(.25f,.57f,.25f);
            var sparks=sparkGo.AddComponent<ParticleSystem>();sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=sparks.main;main.playOnAwake=false;main.loop=false;main.maxParticles=8;main.startLifetime=.16f;main.startSize=.006f;main.startSpeed=.45f;main.gravityModifier=.30f;
            main.startColor=new Color(.85f,.56f,.19f);var emission=sparks.emission;emission.enabled=false;
            sparkGo.GetComponent<ParticleSystemRenderer>().sharedMaterial=Mat("Chispa_Rack",new Color(.85f,.60f,.2f),.1f,2);
            var ambient=group.gameObject.AddComponent<ServerRackAmbient>();ambient.leds=leds.ToArray();ambient.glow=light;ambient.sparks=sparks;
        }
        private static void PolishRack()
        {
            var rack=root.Find("Rack_Servidores_Definitivo");
            if(rack==null || rack.Find("Cristal_Proteccion")!=null)return;
            var mat=Mat("Cristal_Rack",new Color(.12f,.16f,.15f,.045f),.27f);
            mat.SetFloat("_Surface",1);mat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);mat.SetFloat("_ZWrite",0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.SetOverrideTag("RenderType","Transparent");mat.renderQueue=3000;
            Vector3 front=rack.Find("Rack_Fondo").position+Vector3.forward*.51f;
            var glass=Box("Cristal_Proteccion",front,new Vector3(.70f,2.10f,.008f),mat,rack);
            glass.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var handle=rack.Find("Rack_Montante").GetComponent<Renderer>().sharedMaterial;
            Box("Tirador_Puerta_Rack",front+new Vector3(.28f,-.08f,.022f),new Vector3(.025f,.19f,.03f),handle,rack);
        }
    }
}
