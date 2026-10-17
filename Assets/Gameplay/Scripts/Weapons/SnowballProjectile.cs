using System;
using UnityEngine;

namespace Capstone.Gameplay.Weapons
{
    public sealed class SnowballProjectile : MonoBehaviour
    {
        [SerializeField] private float radius = .065f;
        [SerializeField] private float gravity = 5f;
        [SerializeField] private float lifetime = 3f;
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private GameObject impactPuff;
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private Vector3 velocity;
        private Transform owner;
        private float age;
        private bool launched;
        public event Action<RaycastHit> Impact;
        public Vector3 Velocity => velocity;
        public void Launch(Transform shooter, Vector3 initialVelocity)
        { owner=shooter;velocity=initialVelocity;age=0;launched=true; }

        private void Update()
        {
            if(!launched)return;
            float dt=Time.deltaTime;
            Vector3 delta=velocity*dt + Vector3.down*(.5f*gravity*dt*dt);
            velocity+=Vector3.down*gravity*dt;
            float distance=delta.magnitude;
            if(distance>0)
            {
                int count=Physics.SphereCastNonAlloc(transform.position,radius,delta/distance,hits,distance,collisionMask,QueryTriggerInteraction.Ignore);
                int nearest=-1;float best=float.PositiveInfinity;
                for(int i=0;i<count;i++)
                {
                    if(hits[i].transform==transform || hits[i].transform.IsChildOf(transform))continue;
                    if(owner!=null && (hits[i].transform==owner || hits[i].transform.IsChildOf(owner)))continue;
                    if(hits[i].distance<best){best=hits[i].distance;nearest=i;}
                }
                if(nearest>=0)
                {
                    var hit=hits[nearest];transform.position=hit.point+hit.normal*radius;
                    if(impactPuff!=null)Instantiate(impactPuff,hit.point,Quaternion.LookRotation(hit.normal));
                    launched=false;Impact?.Invoke(hit);Destroy(gameObject);return;
                }
                transform.position+=delta;
            }
            age+=dt;if(age>=lifetime)Destroy(gameObject);
        }
    }
}
