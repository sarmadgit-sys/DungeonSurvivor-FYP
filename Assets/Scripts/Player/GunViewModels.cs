using System;
using UnityEngine;
using DungeonSurvivor.Combat;

namespace DungeonSurvivor.Player
{
    public class GunViewModels : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public GunConfig gun;
            public GameObject model;
            public Transform muzzle;
        }

        [SerializeField] private Entry[] models;

        private GunController gunController;

        public Transform CurrentMuzzle { get; private set; }

        private void Awake()
        {
            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                gunController = playerGo.GetComponent<GunController>();
            }
        }

        private void OnEnable()
        {
            if (gunController != null)
            {
                gunController.OnGunChanged += Show;
                Show(gunController.Config);
            }
        }

        private void OnDisable()
        {
            if (gunController != null)
            {
                gunController.OnGunChanged -= Show;
            }
        }

        private void Show(GunConfig gun)
        {
            foreach (Entry entry in models)
            {
                bool active = entry.gun == gun;
                entry.model.SetActive(active);
                if (active)
                {
                    CurrentMuzzle = entry.muzzle;
                }
            }
        }
    }
}
