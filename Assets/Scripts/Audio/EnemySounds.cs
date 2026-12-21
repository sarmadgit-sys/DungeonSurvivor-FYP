using System.Collections;
using UnityEngine;
using DungeonSurvivor.Core;
using DungeonSurvivor.Enemies;

namespace DungeonSurvivor.Audio
{
    [RequireComponent(typeof(Enemy))]
    public class EnemySounds : MonoBehaviour
    {
        private Enemy enemy;
        private EnemySoundSet set;
        private AudioSource loopSource;
        private Vector3 lastPosition;
        private float distanceSinceStep;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
        }

        private void OnEnable()
        {
            enemy.OnAttackStarted += HandleAttack;
            enemy.OnDamaged += HandleDamaged;
            enemy.OnDeath += HandleDeath;
            GameSettings.OnVolumesChanged += ApplyLoopVolume;
        }

        private void OnDisable()
        {
            enemy.OnAttackStarted -= HandleAttack;
            enemy.OnDamaged -= HandleDamaged;
            enemy.OnDeath -= HandleDeath;
            GameSettings.OnVolumesChanged -= ApplyLoopVolume;
        }

        private void Start()
        {
            set = enemy.Sounds;
            lastPosition = transform.position;
            if (set == null)
            {
                return;
            }

            AudioManager.Play(set.spawn, transform.position);
            StartIdleLoop();
        }

        private void Update()
        {
            if (set == null || set.footstep == null || enemy.IsDead)
            {
                return;
            }

            Vector3 moved = transform.position - lastPosition;
            moved.y = 0f;
            lastPosition = transform.position;
            distanceSinceStep += moved.magnitude;
            if (distanceSinceStep >= set.footstepStride)
            {
                distanceSinceStep = 0f;
                AudioManager.Play(set.footstep, transform.position);
            }
        }

        private void HandleAttack(string animationState)
        {
            if (set == null)
            {
                return;
            }

            foreach (AttackSound attack in set.attacks)
            {
                if (attack.cue == null || attack.animationState != animationState)
                {
                    continue;
                }

                if (attack.delays == null || attack.delays.Length == 0)
                {
                    AudioManager.Play(attack.cue, transform.position);
                }
                else
                {
                    foreach (float delay in attack.delays)
                    {
                        StartCoroutine(PlayLater(attack.cue, delay));
                    }
                }
            }
        }

        private IEnumerator PlayLater(SoundCue cue, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!enemy.IsDead || cue == set.deathLate)
            {
                AudioManager.Play(cue, transform.position);
            }
        }

        private void HandleDamaged(float amount)
        {
            if (set != null)
            {
                AudioManager.Play(set.hurt, transform.position);
            }
        }

        private void HandleDeath(Enemy dead)
        {
            if (set == null)
            {
                return;
            }

            StopAllCoroutines();
            AudioManager.Play(set.death, transform.position);
            if (set.deathLate != null && set.deathLateDelay > 0f)
            {
                StartCoroutine(PlayLater(set.deathLate, set.deathLateDelay));
            }

            if (loopSource != null)
            {
                loopSource.Stop();
            }
        }

        private void StartIdleLoop()
        {
            if (set.idleLoop == null || !set.idleLoop.HasClips)
            {
                return;
            }

            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.clip = set.idleLoop.PickClip();
            loopSource.loop = true;
            loopSource.spatialBlend = 1f;
            loopSource.rolloffMode = AudioRolloffMode.Linear;
            loopSource.minDistance = 1f;
            loopSource.maxDistance = set.idleLoop.maxDistance;
            loopSource.time = Random.Range(0f, loopSource.clip.length);
            ApplyLoopVolume();
            loopSource.Play();
        }

        private void ApplyLoopVolume()
        {
            if (loopSource != null && set != null && set.idleLoop != null)
            {
                loopSource.volume = set.idleLoop.volume * AudioManager.CategoryVolume(set.idleLoop.category);
            }
        }
    }
}
