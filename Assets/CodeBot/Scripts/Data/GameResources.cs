using CodeBot.Audio;
using UnityEngine;

namespace CodeBot.Data
{
    /// <summary>
    /// Toate prefaburile și asset-urile folosite la construirea unui nivel, într-un singur loc.
    /// Scena Game are o singură referință la acest asset.
    /// </summary>
    [CreateAssetMenu(menuName = "CodeBot/Game Resources", fileName = "GameResources")]
    public class GameResources : ScriptableObject
    {
        public LevelCatalog catalog;
        public ZoneTheme[] zoneThemes = new ZoneTheme[3];
        public SoundLibrary sounds;

        [Header("Prefaburi celule")]
        public GameObject robotPrefab;
        public GameObject floorPrefab;
        public GameObject goalPrefab;
        public GameObject energyPrefab;
        public GameObject consolePrefab;
        public GameObject gatePrefab;
        public GameObject bridgePrefab;
        public GameObject laserPrefab;
        public GameObject teleporterPrefab;
        public GameObject waterPrefab;

        [Header("Efecte (particule)")]
        public GameObject collectFx;
        public GameObject activateFx;
        public GameObject successFx;
        public GameObject teleportFx;
        public GameObject splashFx;
        public GameObject sparksFx;

        [Header("Materiale pentru mecanisme (grupurile 1, 2, 3)")]
        public Material[] groupMaterials = new Material[3];
        public Color[] groupColors = { new Color(1f, 0.55f, 0.1f), new Color(0.2f, 0.85f, 1f), new Color(0.75f, 0.4f, 1f) };

        public ZoneTheme Theme(Zone z)
        {
            int i = (int)z;
            return zoneThemes != null && i < zoneThemes.Length ? zoneThemes[i] : null;
        }
    }
}
