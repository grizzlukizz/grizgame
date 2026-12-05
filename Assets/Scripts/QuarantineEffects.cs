using System.Collections.Generic;
using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private enum EffectKind { Muzzle, Dash, Impact }

        private sealed class CombatEffect
        {
            public Transform Model;
            public float Remaining, Lifetime;
            public EffectKind Kind;
        }

        private readonly List<CombatEffect> combatEffects=new(24);
        private readonly Stack<CombatEffect>[] effectPool={new(),new(),new()};
        private float trailReady, impactSoundReady;
        private float dashQueuedUntil, dashGuardUntil;

        private void ClearCombatEffects()
        {
            combatEffects.Clear();
            foreach(var pool in effectPool) pool.Clear();
            trailReady=impactSoundReady=dashQueuedUntil=dashGuardUntil=0;
        }

        private void ShowEffect(EffectKind kind,Vector2 point,Vector2 direction)
        {
            if(reducedFlashes || combatEffects.Count>=24) return;
            float lifetime=kind switch {EffectKind.Muzzle=>.062f,EffectKind.Dash=>.17f,_=>.10f};
            Stack<CombatEffect> pool=effectPool[(int)kind];
            if(!pool.TryPop(out CombatEffect effect))
            {
                Transform model=kind switch {
                    EffectKind.Muzzle=>Models.Part(arenaContents,"Muzzle light","plate",Vector3.zero,
                        new Vector3(.20f,.19f,.43f),"FFE698",.62f),
                    EffectKind.Dash=>Models.Block(arenaContents,"Dash streak",Vector3.zero,.36f,.04f,1.22f,"8FD3D2"),
                    _=>Models.Part(arenaContents,"Impact sparks","grip",Vector3.zero,new Vector3(.16f,.19f,.32f),"EECB89",.43f)
                };
                Models.VisualOnly(model);
                effect=new CombatEffect {Model=model,Kind=kind,Lifetime=lifetime};
            }
            float height=kind switch {EffectKind.Dash=>.069f,EffectKind.Muzzle=>1.15f,_=>.79f};
            effect.Remaining=effect.Lifetime;
            effect.Model.SetPositionAndRotation(World(point,height),Quaternion.Euler(0,Yaw(direction),0));
            effect.Model.localScale=Vector3.one;
            effect.Model.gameObject.SetActive(true);
            combatEffects.Add(effect);
        }

        private void UpdateCombatEffects(float dt)
        {
            for(int i=combatEffects.Count-1;i>=0;i--)
            {
                CombatEffect effect=combatEffects[i];
                effect.Remaining-=dt;
                if(effect.Remaining<=0 || reducedFlashes)
                {
                    effect.Model.gameObject.SetActive(false);
                    effectPool[(int)effect.Kind].Push(effect);
                    combatEffects.RemoveAt(i);
                }
                else
                {
                    float scale=Mathf.Lerp(.30f,1,effect.Remaining/effect.Lifetime);
                    effect.Model.localScale=Vector3.one*scale;
                }
            }
        }

        private void CoverImpact(Vector2 point,Vector2 velocity)
        {
            ShowEffect(EffectKind.Impact,point-velocity.normalized*.037f,velocity);
            if(elapsed<impactSoundReady) return;
            impactSoundReady=elapsed+.085f;
            SoundAt("impact",point,.43f);
        }
    }
}
