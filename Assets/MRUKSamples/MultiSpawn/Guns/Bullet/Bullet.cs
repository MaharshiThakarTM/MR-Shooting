// Copyright (c) Meta Platforms, Inc. and affiliates.

using Meta.XR.Samples;
using MRUtilityKitSample.NavMesh;
using UnityEngine;
using UnityEngine.UI;

namespace Meta.XR.MRUtilityKitSamples.FindMultiSpawn
{
    /// <summary>
    /// A bullet projectile that moves forward and handles collisions with targets and surfaces.
    /// </summary>
    [MetaCodeSample("MRUKSample-FindMultiSpawn")]
    public class Bullet : MonoBehaviour
    {
        /// <summary>
        /// The speed at which the bullet travels in units per second.
        /// </summary>
        public Pool BulletPool;
        public Pool SurfaceHitPool;
        public Pool TargetHitPool;
        public float Speed = 30f;
        public Vector3 ControllerVelocity;
        [SerializeField] private float maxDistance = 100f;
        [SerializeField] private float maxTime = 3f;
        [SerializeField] private LayerMask collisionLayers = ~0; // All layers by default
        [SerializeField] private GameObject vfxTargetHit;
        [SerializeField] private GameObject vfxSurfaceHit;
        [SerializeField] private GameObject missScoreLabel;
        private float _distanceTraveled;
        private TrailRenderer _trailRenderer;
        //private MultiSpawnMenu _multiSpawnMenu;
        [Header("Audio")]
        /// <summary>
        /// The audio source used to play gun sound effects.
        /// </summary>
        [SerializeField] private AudioClip _wallHitSound;
        [SerializeField] private AudioClip[] _targetHitSound;
        [SerializeField] private float _volume = 1f;

        private Vector3 _velocity;          // replaces recalculating direction every frame
        private Vector3 _lastPosition;

        private void Start()
        {
            _trailRenderer = GetComponent<TrailRenderer>();

            // Add self-destruct component
            //var destroyer = gameObject.AddComponent<DestroyAfterSeconds>();
            //destroyer.Seconds = maxTime; // Destroy after 3 seconds if no collision occurs
            //_multiSpawnMenu = FindAnyObjectByType<MultiSpawnMenu>();
        }

        private void OnEnable()
        {
            _distanceTraveled = 0;
            _velocity = (transform.forward * Speed) + ControllerVelocity; // bake controller velocity in once
            _lastPosition = transform.position;
            ResetTrail();
        }

        // Update is called once per frame
        private void Update()
        {
            /*// Move the bullet forward
            var moveDistance = Speed * Time.deltaTime;
            *//*var movement = transform.forward * moveDistance;
            var m = Vector3.Cross(movement, ControllerVelocity);*//*

            Vector3 bulletVelocity = transform.forward * Speed;

            Vector3 totalVelocity = bulletVelocity + ControllerVelocity;

            var movement = totalVelocity * Time.deltaTime;


            // Check for collision before moving
            var hit = CheckForCollision(movement, out var hitInfo);

            if (hit)
            {
                // Handle collision
                HandleCollision(hitInfo);
                return; // Stop updating after collision
            }

            // Move forward if no collision
            transform.position += movement;
            //transform.position += m;
            _distanceTraveled += moveDistance;

            // Check if maximum distance has been reached
            if (_distanceTraveled >= maxDistance)
            {
                //Destroy(gameObject);
                BulletPool.Release(this.gameObject);
            }*/

            // Move using full velocity (bullet direction + inherited controller velocity)
            transform.position += _velocity * Time.deltaTime;

            // Orient bullet to face direction of travel
            if (_velocity.sqrMagnitude > 0f)
                transform.forward = _velocity.normalized;

            // Optional gravity — uncomment if you want ballistic arc
             _velocity += Vector3.down * 9.81f * Time.deltaTime;

            // Collision — check displacement since last frame (catches fast-moving bullets)
            Vector3 displacement = transform.position - _lastPosition;
            var hit = CheckForCollision(displacement, out var hitInfo);
            if (hit)
            {
                HandleCollision(hitInfo);
                _lastPosition = transform.position;
                return;
            }

            // Track distance using actual world displacement, not just forward speed
            _distanceTraveled += displacement.magnitude;
            _lastPosition = transform.position;

            if (_distanceTraveled >= maxDistance)
            {
                BulletPool.Release(this.gameObject);
            }
        }

        private bool CheckForCollision(Vector3 movement, out RaycastHit hitInfo)
        {
            // Cast a ray in the direction of movement
            var hit = Physics.Raycast(transform.position, movement.normalized, out hitInfo, movement.magnitude);
            return hit;
        }

        private void HandleCollision(RaycastHit hitInfo)
        {
            // Position the bullet at the impact point
            transform.position = hitInfo.point;
            if (hitInfo.collider.tag == "Target")
            {
                //hitInfo.collider.gameObject.GetComponentInParent<Target>().GetDestroyedByBullet();
                //Instantiate(vfxTargetHit, hitInfo.point, Quaternion.LookRotation(hitInfo.normal));

                var instancedBulletMark = TargetHitPool.Get();
                instancedBulletMark.transform.position = hitInfo.point + hitInfo.normal * .01f;
                instancedBulletMark.transform.rotation = Quaternion.LookRotation(hitInfo.normal);
                instancedBulletMark.gameObject.SetActive(true);
                LeanTween.delayedCall(1, () =>
                {
                    TargetHitPool.Release(instancedBulletMark);
                });
                //GunAudioSource.PlayOneShot(_targetHitSound[Random.Range(0, _targetHitSound.Length)]);
            }
            else
            {
                //var instancedBulletMark = Instantiate(vfxSurfaceHit, hitInfo.point + hitInfo.normal * .01f, Quaternion.LookRotation(hitInfo.normal));

                var instancedBulletMark = SurfaceHitPool.Get();
                instancedBulletMark.transform.position = hitInfo.point + hitInfo.normal * .01f;
                instancedBulletMark.transform.rotation = Quaternion.LookRotation(hitInfo.normal);
                instancedBulletMark.gameObject.SetActive(true);
                //shellInstance.AddComponent<DestroyAfterSeconds>().Seconds = 2;
                LeanTween.delayedCall(1, () =>
                {
                    SurfaceHitPool.Release(instancedBulletMark);
                });

                //AudioSource.PlayClipAtPoint(_wallHitSound, hitInfo.point, _volume);
                /*if (hitInfo.transform.GetComponent<Button>())
                {
                    hitInfo.transform.GetComponent<Button>().onClick.Invoke();
                    instancedBulletMark.transform.parent = hitInfo.transform;
                }
                else
                {
                    if (_multiSpawnMenu && _multiSpawnMenu.isTimerRunning)
                    {
                        Instantiate(missScoreLabel, hitInfo.point + hitInfo.normal * .01f,
                            Quaternion.LookRotation(hitInfo.point - _multiSpawnMenu.Camera.transform.position),
                            _multiSpawnMenu.transform);
                        _multiSpawnMenu.Timer += .5f;
                    }
                }*/
            }

            // Stop the trail from growing
            if (_trailRenderer != null)
            {
                _trailRenderer.emitting = false;
            }

            // Disable movement
            enabled = false;

            // Destroy after a short delay to allow the trail to be visible
            //Destroy(gameObject, _trailRenderer != null ? _trailRenderer.time : 0.1f);
            BulletPool.Release(this.gameObject, _trailRenderer != null ? _trailRenderer.time : 0.1f);
        }

        public void ResetTrail()
        {
            if (_trailRenderer == null) return;
            _trailRenderer.emitting = false;
            _trailRenderer.Clear();
            _trailRenderer.emitting = true;
        }
    }
}