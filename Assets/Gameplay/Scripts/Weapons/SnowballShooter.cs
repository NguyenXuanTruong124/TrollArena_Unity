using System;
using UnityEngine;

namespace Capstone.Gameplay.Weapons
{
    // Separate weapon animation. Never edits or replaces the approved locomotion clips.
    [DefaultExecutionOrder(100)]
    public sealed class SnowballShooter : MonoBehaviour
    {
        public Transform owner;
        public Transform recoilPivot;
        public Transform muzzle;
        public Transform rightGrip;
        public Transform upperArm, foreArm, hand;
        public SnowballProjectile projectilePrefab;
        public GameObject muzzlePuff;
        public Animation weaponAnimation;
        public AnimationClip fireClip;
        [Header("Tunable presentation values - not finalized game balance")]
        public float projectileSpeed=12f;
        public float shotInterval=.45f;
        public float releaseDelay=.02f;
        public float equipBlendSeconds=.18f;
        public bool equipped=true;
        private float nextShot, shotAt;
        private bool pending;
        private float weight;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private bool offsetApplied;
        private Quaternion upperBase, foreBase, handBase;
        public int ShotsFired { get; private set; }
        //public SnowballProjectile LastProjectile { get; private set; }
        public float GripError { get; private set; }
        public event Action<SnowballProjectile> Shot;

        private void Awake()
        {
            if(recoilPivot!=null){homePosition=recoilPivot.localPosition;homeRotation=recoilPivot.localRotation;}
            if(weaponAnimation!=null && fireClip!=null && weaponAnimation.GetClip(fireClip.name)==null)
                weaponAnimation.AddClip(fireClip,fireClip.name);
        }

        public bool TryFire()
        {
            if(!enabled || !equipped || pending || Time.time<nextShot || muzzle==null || projectilePrefab==null || weight<.95f)return false;
            shotAt=Time.time;nextShot=Time.time+shotInterval;pending=true;
            if(weaponAnimation!=null && fireClip!=null){weaponAnimation.Stop();weaponAnimation.Play(fireClip.name);}
            return true;
        }

        public void SetEquipped(bool value)
        {
            equipped=value;
            if(!value){pending=false;if(weaponAnimation!=null)weaponAnimation.Stop();ResetRecoil();}
        }

        // Remove last frame's IK before Animator evaluation, avoiding accumulation on unkeyed bones.
        private void Update()
        {
            RestoreArm();
            weight=Mathf.MoveTowards(weight,equipped?1:0,Time.deltaTime/Mathf.Max(.001f,equipBlendSeconds));
        }

        private void LateUpdate()
        {
            if(recoilPivot==null)return;
            if(weaponAnimation!=null && !weaponAnimation.isPlaying)ResetRecoil();
            if(upperArm!=null && foreArm!=null && hand!=null && rightGrip!=null && weight>0)
            {
                upperBase=upperArm.localRotation;foreBase=foreArm.localRotation;handBase=hand.localRotation;
                SolveArm();offsetApplied=true;
            }
            if(pending && Time.time-shotAt>=releaseDelay)
            {
                pending=false;
                //LastProjectile=Instantiate(projectilePrefab,muzzle.position,muzzle.rotation);
                //LastProjectile.Launch(owner,muzzle.forward*projectileSpeed);
                if(muzzlePuff!=null)Instantiate(muzzlePuff,muzzle.position,muzzle.rotation);
                //ShotsFired++;Shot?.Invoke(LastProjectile);
            }
        }

        private void SolveArm()
        {
            Vector3 a=upperArm.position,b=foreArm.position,c=hand.position;
            float l1=Vector3.Distance(a,b),l2=Vector3.Distance(b,c);
            Vector3 toward=rightGrip.position-a;
            float distance=Mathf.Clamp(toward.magnitude,Mathf.Abs(l1-l2)+.001f,(l1+l2)*.98f);
            Vector3 direction=toward.normalized;
            Vector3 pole=(owner!=null?owner.TransformDirection(new Vector3(-1,-.6f,-.15f)):Vector3.left);
            Vector3 bend=Vector3.ProjectOnPlane(pole,direction).normalized;
            if(bend.sqrMagnitude<.001f)bend=Vector3.ProjectOnPlane(Vector3.down,direction).normalized;
            float along=(l1*l1-l2*l2+distance*distance)/(2*distance);
            float height=Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));
            Vector3 elbow=a+direction*along+bend*height;
            Quaternion u0=upperArm.rotation;
            upperArm.rotation=Quaternion.FromToRotation(b-a,elbow-a)*u0;
            Quaternion f0=foreArm.rotation;
            Vector3 goal=a+direction*distance;
            foreArm.rotation=Quaternion.FromToRotation(hand.position-foreArm.position,goal-foreArm.position)*f0;
            upperArm.localRotation=Quaternion.Slerp(upperBase,upperArm.localRotation,weight);
            foreArm.localRotation=Quaternion.Slerp(foreBase,foreArm.localRotation,weight);
            GripError=Vector3.Distance(hand.position,rightGrip.position);
        }

        private void RestoreArm()
        {
            if(!offsetApplied)return;
            if(upperArm!=null)upperArm.localRotation=upperBase;
            if(foreArm!=null)foreArm.localRotation=foreBase;
            if(hand!=null)hand.localRotation=handBase;
            offsetApplied=false;
        }
        private void ResetRecoil(){if(recoilPivot!=null){recoilPivot.localPosition=homePosition;recoilPivot.localRotation=homeRotation;}}
        private void OnDisable(){RestoreArm();ResetRecoil();pending=false;}
    }
}
