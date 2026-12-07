using UnityEngine;

namespace CodeBot.Data
{
    /// <summary>
    /// Aspectul unei zone: materiale, cer, lumină, decor. Fiecare dintre cele 3 zone are propriul asset,
    /// astfel încât Laboratorul, Grădina și Centrala arată diferit, dar folosesc aceleași prefaburi.
    /// </summary>
    [CreateAssetMenu(menuName = "CodeBot/Zone Theme", fileName = "ZoneTheme")]
    public class ZoneTheme : ScriptableObject
    {
        public Zone zone;

        [Header("Materiale celule")]
        public Material floorMaterial;
        public Material floorAltMaterial;
        public Material wallMaterial;
        public Material obstacleMaterial;

        [Header("Prefaburi specifice zonei")]
        public GameObject wallPrefab;
        public GameObject obstaclePrefab;
        [Tooltip("Decor generat în jurul nivelului (copaci, utilaje...)")]
        public GameObject[] decorPrefabs;
        [Tooltip("Iarbă / detalii mici puse pe celulele de podea")]
        public GameObject[] groundDetailPrefabs;
        [Range(0f, 1f)] public float groundDetailChance = 0f;

        [Tooltip("Fundal mare așezat sub nivel (podeaua laboratorului, adâncul centralei)")]
        public GameObject backdropPrefab;

        [Header("Golul de sub hartă")]
        [Tooltip("True = apă (Grădina); false = gol întunecat")]
        public bool waterBelow;
        public Material waterMaterial;
        public Material abyssMaterial;

        [Header("Atmosferă")]
        public Material skybox;
        public Color sunColor = Color.white;
        [Range(0f, 3f)] public float sunIntensity = 1.2f;
        public Vector3 sunEuler = new Vector3(50f, -35f, 0f);
        public Color ambientSky = new Color(0.5f, 0.6f, 0.7f);
        public Color ambientEquator = new Color(0.4f, 0.45f, 0.5f);
        public Color ambientGround = new Color(0.2f, 0.2f, 0.25f);
        public bool fog;
        public Color fogColor = Color.gray;
        public float fogStart = 25f;
        public float fogEnd = 60f;
        public Color cameraBackground = new Color(0.08f, 0.1f, 0.14f);
    }
}
