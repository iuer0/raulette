using UnityEngine;
namespace Lacetania.Roulette
{
    public sealed class ServerRackAmbient:MonoBehaviour
    {
        public Renderer[] leds;
        public Light glow;
        public ParticleSystem sparks;
        private MaterialPropertyBlock block;
        private float nextLed,nextSpark;
        private AudioSource fan;
        private AudioClip clip;
        private System.Random rng;
        private static readonly int Emission=Shader.PropertyToID("_EmissionColor");
        private void Awake()
        {
            block=new MaterialPropertyBlock();
            rng=new System.Random(4721);nextSpark=Time.time+18;
            fan=gameObject.AddComponent<AudioSource>();fan.playOnAwake=false;fan.loop=true;
            fan.spatialBlend=1;fan.minDistance=1.2f;fan.maxDistance=8;fan.rolloffMode=AudioRolloffMode.Logarithmic;
            const int rate=22050;var samples=new float[rate*2];float filtered=0;
            for(int i=0;i<samples.Length;i++)
            {
                filtered=Mathf.Lerp(filtered,(float)rng.NextDouble()*2-1,.07f);
                float t=i/(float)rate;
                samples[i]=filtered*.17f+Mathf.Sin(t*120*Mathf.PI*2)*.018f+Mathf.Sin(t*60*Mathf.PI*2)*.014f;
            }
            clip=AudioClip.Create("Ventiladores_Rack",samples.Length,1,rate,false);clip.SetData(samples,0);fan.clip=clip;fan.Play();
        }
        private void Update()
        {
            fan.volume=GamePreferences.Effects*.30f;
            if(Time.time>=nextLed)
            {
                nextLed=Time.time+.09f;
                for(int i=0;i<leds.Length;i++)
                {
                    if(leds[i]==null)continue;
                    float pulse=.35f+.35f*Mathf.Sin(Time.time*(.7f+i*.037f)+i);
                    float flicker=rng.NextDouble()<.16?.02f:1;
                    Color color=i%7==0?new Color(.8f,.24f,.03f):i%3==0?new Color(.06f,.32f,.52f):new Color(.06f,.55f,.22f);
                    block.SetColor(Emission,color*(pulse*flicker*2.5f));leds[i].SetPropertyBlock(block);
                }
                if(glow!=null)glow.intensity=.10f+.045f*Mathf.Sin(Time.time*.8f);
            }
            if(Time.time>=nextSpark)
            {
                nextSpark=Time.time+24+(float)rng.NextDouble()*35;
                if(sparks!=null)sparks.Emit(3);
            }
        }
        private void OnDestroy(){if(clip!=null)Destroy(clip);}
    }
}
