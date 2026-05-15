// Copyright (c) Meta Platforms, Inc. and affiliates.

using System.Collections;
using Meta.XR.Samples;
using MRUtilityKitSample.NavMesh;
using Unity.VisualScripting;
using UnityEngine;

namespace Meta.XR.MRUtilityKitSamples.FindMultiSpawn
{
    public enum Hand
    {
        Left,
        Right
    }

    [MetaCodeSample("MRUKSample-FindMultiSpawn")]
    public class GunShot : MonoBehaviour
    {
        public Hand hand;
        public Transform ControllerAnchor;
        [SerializeField] private GameObject _slider;
        [SerializeField] private GameObject _muzzleFlashVFX;
        [SerializeField] private GameObject _shell;
        [SerializeField] private Transform _shellEmitter;
        [SerializeField] private AnimationCurve _sliderCurve;
        [SerializeField] private AnimationCurve _recoilCurve;
        [SerializeField] private Vector3 _recoilPosition;
        [SerializeField] private Quaternion _recoilRotation;

        [SerializeField] private Transform _gunBarrel;
        [SerializeField] private GameObject _bullet;
        [SerializeField] private float _bulletSpeed = 10;
        private Vector3 _sliderStartPos;
        private float _timer;
        private Transform _container;
        private Coroutine _sliderAnimationCoroutine;
        private Coroutine _recoilAnimationCoroutine;
        [Header("Audio")]
        private AudioSource _audioSource;
        [SerializeField] private AudioClip[] _shotSound;
        [SerializeField] private float _volume = 1;

        [Space]
        [SerializeField] private Pool _bulletPool;
        [SerializeField] private Pool _shellPool;
        [SerializeField] private Pool _surfaceHitPool;
        [SerializeField] private Pool _TargetHitPool;

        private Vector3 _controllerPreviousPosition;
        [SerializeField] private Vector3 _controllerVelocity;

        private void Start()
        {
            _sliderStartPos = _slider.transform.localPosition;
            _container = transform.GetChild(0);
            _audioSource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            _timer += Time.deltaTime;

            _controllerVelocity = (ControllerAnchor.position - _controllerPreviousPosition) / Time.deltaTime;
            _controllerPreviousPosition = ControllerAnchor.position;
        }

        private void LateUpdate()
        {
            if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch) && hand == Hand.Right)
            {
                Shoot();
            }
            else if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.LTouch) && hand == Hand.Left)
            {
                Shoot();
            }
        }

        private void Shoot()
        {
            if (_sliderAnimationCoroutine != null)
            {
                StopCoroutine(_sliderAnimationCoroutine);
            }

            if (_recoilAnimationCoroutine != null)
            {
                StopCoroutine(_recoilAnimationCoroutine);
            }

            if (_shell)
            {
                //var shellInstance = Instantiate(_shell, _shellEmitter.position, _shellEmitter.rotation);
                var shellInstance = _shellPool.Get();
                shellInstance.transform.position = _shellEmitter.position;
                shellInstance.transform.rotation = _shellEmitter.rotation;
                shellInstance.gameObject.SetActive(true);
                //shellInstance.AddComponent<DestroyAfterSeconds>().Seconds = 2;
                var shellRigidbody = shellInstance.GetComponent<Rigidbody>();
                shellRigidbody.isKinematic = false;
                shellRigidbody.AddForce(_shellEmitter.up * Random.Range(4, 8));
                shellRigidbody.angularVelocity = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f) * Random.Range(-100, 100));
                LeanTween.delayedCall(2, () =>
                {
                    shellRigidbody.isKinematic = true;
                    _shellPool.Release(shellInstance);
                });
            }

            if (_muzzleFlashVFX.activeSelf)
            {
                _muzzleFlashVFX.SetActive(false);
            }

            _muzzleFlashVFX.SetActive(true);
            _timer = 0;
            _sliderAnimationCoroutine = StartCoroutine(SliderAnimation());
            _recoilAnimationCoroutine = StartCoroutine(RecoilAnimation());
            //var _instBullet = Instantiate(_bullet, _gunBarrel.position, _gunBarrel.rotation).GetComponent<Bullet>();
            //AudioSource.PlayClipAtPoint(_shotSound[Random.Range(0, _shotSound.Length)], transform.position, _volume);

            /*var controller = hand == Hand.Right ? OVRInput.Controller.RTouch : OVRInput.Controller.LTouch;

            var controllerVelocity = OVRInput.GetLocalControllerVelocity(controller);

            // Offset spawn position by one frame of movement
            var spawnPosition = _gunBarrel.position + _controllerVelocity * Time.deltaTime;
            var spawnRotation = _gunBarrel.rotation;*/

            // Use spawnPosition instead of _gunBarrel.position below

            var _instBullet = _bulletPool.Get().GetComponent<Bullet>();
            _instBullet.transform.position = _gunBarrel.position;
            _instBullet.transform.rotation = _gunBarrel.rotation;
            /*_instBullet.transform.position = spawnPosition;
            _instBullet.transform.rotation = spawnRotation;*/
            _instBullet.ControllerVelocity = _controllerVelocity;
            _instBullet.BulletPool = _bulletPool;
            _instBullet.SurfaceHitPool = _surfaceHitPool;
            _instBullet.TargetHitPool = _TargetHitPool;
            _instBullet.Speed = _bulletSpeed;
            _instBullet.gameObject.SetActive(true);
            _instBullet.enabled = true;
            _audioSource.clip = _shotSound[Random.Range(0, _shotSound.Length)];
            _audioSource.volume = _volume;
            _audioSource.Play();
        }

        private IEnumerator SliderAnimation()
        {
            while (_timer < _sliderCurve.keys[_sliderCurve.length - 1].time)
            {
                _slider.transform.localPosition = _sliderStartPos + _sliderCurve.Evaluate(_timer) * Vector3.forward;
                yield return null;
            }

            _slider.transform.localPosition = _sliderStartPos;
        }

        private IEnumerator RecoilAnimation()
        {
            while (_timer < _recoilCurve.keys[_recoilCurve.length - 1].time)
            {
                _container.localPosition = Vector3.Lerp(Vector3.zero, _recoilPosition, _recoilCurve.Evaluate(_timer));
                _container.localRotation =
                    Quaternion.Lerp(Quaternion.identity, _recoilRotation, _recoilCurve.Evaluate(_timer));

                yield return null;
            }

            _container.transform.localPosition = Vector3.zero;
            _container.transform.localRotation = Quaternion.identity;
        }

        [ContextMenu("Assign Current Pose to Recoil")]
        public void AssignCurrentPoseToRecoil()
        {
            var container = transform.GetChild(0);
            _recoilPosition = container.localPosition;
            _recoilRotation = container.localRotation;
        }
    }
}