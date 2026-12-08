using UnityEngine;

namespace HikingWorld
{
    /// <summary>Short, quiet procedural cloth feedback; no external audio asset dependency.</summary>
    public sealed class HikingEquipmentFeedback : MonoBehaviour
    {
        AudioSource source;
        AudioClip cloth;
        float nextSound;
        void Awake()
        {
            source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false; source.spatialBlend=1; source.minDistance=.35f; source.maxDistance=3;
            source.rolloffMode=AudioRolloffMode.Linear;
            const int rate=22050,count=5512;
            var samples=new float[count]; var random=new System.Random(731);
            float low=0;
            for(int i=0;i<count;i++)
            {
                float noise=(float)random.NextDouble()*2-1;
                low=Mathf.Lerp(low,noise,.18f);
                float t=(float)i/count;
                samples[i]=(noise-low)*Mathf.Sin(t*Mathf.PI)*(.5f+.5f*Mathf.Sin(t*47))*.17f;
            }
            cloth=AudioClip.Create("Canvas movement",count,1,rate,false); cloth.SetData(samples,0);
        }
        public void Play(float pitch=1)
        {
            if(Time.unscaledTime<nextSound || source==null) return;
            nextSound=Time.unscaledTime+.12f;
            source.pitch=pitch; source.PlayOneShot(cloth,.32f);
        }
        void OnDestroy() { if(cloth!=null) Destroy(cloth); if(source!=null) Destroy(source); }
    }
}
