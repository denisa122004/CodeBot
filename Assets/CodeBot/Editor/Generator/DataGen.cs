using System.Collections.Generic;
using CodeBot.Audio;
using CodeBot.Core;
using CodeBot.Data;
using CodeBot.UI;
using UnityEditor;
using UnityEngine;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Asset-urile de date (ScriptableObject): cele 12 niveluri din Tools/levels.json, catalogul,
    /// temele celor 3 zone, GameResources (toate prefaburile) și UISkin (iconițe și culori).
    /// </summary>
    public static class DataGen
    {
        public const string Folder = "Assets/CodeBot/Generated/Data";
        public const string LevelsFolder = "Assets/CodeBot/Generated/Levels";
        public const string ResourcesPath = Folder + "/GameResources.asset";
        public const string CatalogPath = Folder + "/LevelCatalog.asset";
        public const string SkinPath = Folder + "/UISkin.asset";

        private static T LoadOrCreate<T>(string path, out bool write) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(a, path);
                write = true;
            }
            else write = GenGuard.CanWrite(path);
            return a;
        }

        private static void Done(Object a, string path)
        {
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssetIfDirty(a);
            GenGuard.Record(path);
        }

        public static LevelCatalog GenerateLevels()
        {
            GenGuard.EnsureFolder(LevelsFolder);
            GenGuard.EnsureFolder(Folder);
            var file = LevelJson.Load();
            var catalog = LoadOrCreate<LevelCatalog>(CatalogPath, out bool writeCatalog);
            var list = new List<LevelData>();
            foreach (var e in file.levels)
            {
                // validare înainte de a scrie: harta trebuie să fie parsabilă
                e.BuildLayout();
                string path = $"{LevelsFolder}/Level{e.number:00}.asset";
                var data = LoadOrCreate<LevelData>(path, out bool write);
                if (write)
                {
                    LevelJson.CopyTo(e, data);
                    data.name = $"Level{e.number:00}";
                    Done(data, path);
                }
                list.Add(data);
            }
            if (writeCatalog)
            {
                catalog.levels = list;
                Done(catalog, CatalogPath);
            }
            return catalog;
        }

        public static ZoneTheme[] GenerateThemes()
        {
            var lab = Theme("Theme_Lab", Zone.Laboratory, t =>
            {
                t.floorMaterial = MaterialGen.Get("Floor_Lab");
                t.floorAltMaterial = MaterialGen.Get("Floor_Lab_Alt");
                t.wallMaterial = MaterialGen.Get("Wall_Lab");
                t.wallPrefab = PrefabGen.Get("Wall_Lab");
                t.obstaclePrefab = PrefabGen.Get("Crate");
                t.decorPrefabs = new[] { PrefabGen.Get("Lab_ServerRack"), PrefabGen.Get("Lab_Desk"), PrefabGen.Get("Lab_Tank"), PrefabGen.Get("Crate") };
                t.groundDetailPrefabs = new GameObject[0];
                t.groundDetailChance = 0f;
                t.backdropPrefab = PrefabGen.Get("Lab_Backdrop");
                t.waterBelow = false;
                t.skybox = MaterialGen.Get("Sky_Lab");
                t.sunColor = new Color(1f, 0.97f, 0.92f);
                t.sunIntensity = 1.25f;
                t.sunEuler = new Vector3(55f, -30f, 0f);
                t.ambientSky = new Color(0.55f, 0.62f, 0.72f);
                t.ambientEquator = new Color(0.42f, 0.46f, 0.52f);
                t.ambientGround = new Color(0.2f, 0.22f, 0.26f);
                t.fog = false;
                t.cameraBackground = new Color(0.12f, 0.15f, 0.2f);
            });
            var garden = Theme("Theme_Garden", Zone.Garden, t =>
            {
                t.floorMaterial = MaterialGen.Get("Floor_Garden");
                t.floorAltMaterial = MaterialGen.Get("Floor_Garden_Alt");
                t.wallMaterial = MaterialGen.Get("Tree_Leaves");
                t.wallPrefab = PrefabGen.Get("Tree");
                t.obstaclePrefab = PrefabGen.Get("Rock");
                t.decorPrefabs = new[] { PrefabGen.Get("Garden_Tree"), PrefabGen.Get("Garden_TechTree"), PrefabGen.Get("Garden_Island"), PrefabGen.Get("Garden_Lamp"), PrefabGen.Get("Garden_Island") };
                t.groundDetailPrefabs = new[] { PrefabGen.Get("Grass"), PrefabGen.Get("Grass"), PrefabGen.Get("Flowers") };
                t.groundDetailChance = 0.45f;
                t.backdropPrefab = null;
                t.waterBelow = true;
                t.waterMaterial = MaterialGen.Get("Water");
                t.skybox = MaterialGen.Get("Sky_Garden");
                t.sunColor = new Color(1f, 0.95f, 0.85f);
                t.sunIntensity = 1.45f;
                t.sunEuler = new Vector3(48f, -40f, 0f);
                t.ambientSky = new Color(0.6f, 0.75f, 0.95f);
                t.ambientEquator = new Color(0.5f, 0.6f, 0.55f);
                t.ambientGround = new Color(0.25f, 0.3f, 0.25f);
                t.fog = true;
                t.fogColor = new Color(0.68f, 0.8f, 0.92f);
                t.fogStart = 45f;
                t.fogEnd = 90f;
                t.cameraBackground = new Color(0.55f, 0.75f, 0.95f);
            });
            var plant = Theme("Theme_Plant", Zone.PowerPlant, t =>
            {
                t.floorMaterial = MaterialGen.Get("Floor_Plant");
                t.floorAltMaterial = MaterialGen.Get("Floor_Plant_Alt");
                t.wallMaterial = MaterialGen.Get("Metal_Dark");
                t.wallPrefab = PrefabGen.Get("Machine");
                t.obstaclePrefab = PrefabGen.Get("Barrel");
                t.decorPrefabs = new[] { PrefabGen.Get("Plant_Pillar"), PrefabGen.Get("Plant_Tower"), PrefabGen.Get("Plant_Pipes"), PrefabGen.Get("Plant_Pillar") };
                t.groundDetailPrefabs = new GameObject[0];
                t.groundDetailChance = 0f;
                t.backdropPrefab = PrefabGen.Get("Plant_Backdrop");
                t.waterBelow = false;
                t.abyssMaterial = MaterialGen.Get("Abyss");
                t.skybox = MaterialGen.Get("Sky_Plant");
                t.sunColor = new Color(0.85f, 0.8f, 1f);
                t.sunIntensity = 1.0f;
                t.sunEuler = new Vector3(60f, 20f, 0f);
                t.ambientSky = new Color(0.4f, 0.38f, 0.6f);
                t.ambientEquator = new Color(0.3f, 0.3f, 0.42f);
                t.ambientGround = new Color(0.08f, 0.08f, 0.12f);
                t.fog = true;
                t.fogColor = new Color(0.12f, 0.1f, 0.2f);
                t.fogStart = 40f;
                t.fogEnd = 85f;
                t.cameraBackground = new Color(0.06f, 0.05f, 0.1f);
            });
            return new[] { lab, garden, plant };
        }

        private static ZoneTheme Theme(string name, Zone zone, System.Action<ZoneTheme> fill)
        {
            string path = $"{Folder}/{name}.asset";
            var t = LoadOrCreate<ZoneTheme>(path, out bool write);
            if (!write) return t;
            t.zone = zone;
            fill(t);
            Done(t, path);
            return t;
        }

        public static GameResources GenerateResources(LevelCatalog catalog, ZoneTheme[] themes, SoundLibrary sounds)
        {
            var r = LoadOrCreate<GameResources>(ResourcesPath, out bool write);
            if (!write) return r;
            r.catalog = catalog;
            r.zoneThemes = themes;
            r.sounds = sounds;
            r.robotPrefab = PrefabGen.Get("Robot");
            r.floorPrefab = PrefabGen.Get("Floor");
            r.goalPrefab = PrefabGen.Get("Goal");
            r.energyPrefab = PrefabGen.Get("Energy");
            r.consolePrefab = PrefabGen.Get("Console");
            r.gatePrefab = PrefabGen.Get("Gate");
            r.bridgePrefab = PrefabGen.Get("Bridge");
            r.laserPrefab = PrefabGen.Get("Laser");
            r.teleporterPrefab = PrefabGen.Get("Teleporter");
            r.waterPrefab = PrefabGen.Get("Water");
            r.collectFx = PrefabGen.Get("FX_Collect");
            r.activateFx = PrefabGen.Get("FX_Activate");
            r.successFx = PrefabGen.Get("FX_Success");
            r.teleportFx = PrefabGen.Get("FX_Teleport");
            r.splashFx = PrefabGen.Get("FX_Splash");
            r.sparksFx = PrefabGen.Get("FX_Sparks");
            r.groupMaterials = new[] { MaterialGen.Get("Group_1"), MaterialGen.Get("Group_2"), MaterialGen.Get("Group_3") };
            r.groupColors = new[] { new Color(1f, 0.55f, 0.1f), new Color(0.15f, 0.8f, 1f), new Color(0.75f, 0.4f, 1f) };
            Done(r, ResourcesPath);
            return r;
        }

        public static UISkin GenerateSkin()
        {
            var s = LoadOrCreate<UISkin>(SkinPath, out bool write);
            if (!write) return s;
            UISkin.CommandStyle St(CommandType t, string icon, Color c, string key) =>
                new UISkin.CommandStyle { type = t, icon = TextureGen.LoadSprite(icon), color = c, shortcut = key };
            s.commands = new[]
            {
                St(CommandType.Forward, "icon_forward", new Color(0.15f, 0.7f, 1f), "1 / ↑"),
                St(CommandType.TurnLeft, "icon_left", new Color(0.35f, 0.5f, 1f), "2 / ←"),
                St(CommandType.TurnRight, "icon_right", new Color(0.35f, 0.5f, 1f), "3 / →"),
                St(CommandType.Jump, "icon_jump", new Color(1f, 0.55f, 0.15f), "4"),
                St(CommandType.Interact, "icon_interact", new Color(1f, 0.78f, 0.15f), "5"),
                St(CommandType.Wait, "icon_wait", new Color(0.65f, 0.55f, 0.9f), "6"),
                St(CommandType.RepeatStart, "icon_repeat", new Color(0.3f, 0.85f, 0.5f), "7"),
                St(CommandType.RepeatEnd, "icon_repeat_end", new Color(0.3f, 0.85f, 0.5f), "8"),
            };
            s.rounded = TextureGen.LoadSprite("ui_rounded");
            s.lockIcon = TextureGen.LoadSprite("icon_lock");
            s.starIcon = TextureGen.LoadSprite("icon_star");
            s.checkIcon = TextureGen.LoadSprite("icon_check");
            Done(s, SkinPath);
            return s;
        }
    }
}
