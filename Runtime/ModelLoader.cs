using UnityEngine;
using UnityEngine.Networking;
using System.Collections.Generic;
using System.Threading.Tasks;
using GLTFast;

namespace OpenModel
{
    public static class ModelLoader
    {
        [System.Serializable]
        public class HumanBoneJsonData
        {
            [System.Serializable]
            public class Bone
            {
                public string name;
                public string map;
            }

            public Bone[] bones;
        }

        private const string SERVICE_URL = "http://163.44.122.155:8010/";
        private const string MODEL_URL = SERVICE_URL + "download/glb/";
        private const string AVATER_URL = SERVICE_URL + "download/avater/";

        public static async Task<GameObject> Instantiate(string uuid, Vector3 position, Quaternion rotation)
        {
            var gltf = new GltfImport();
            var response = await gltf.Load(MODEL_URL + uuid);
            if (response)
            {
                // オブジェクトを生成する
                var tmpObj = new GameObject();
                await gltf.InstantiateMainSceneAsync(tmpObj.transform);
                var model = tmpObj.transform.GetChild(0);
                model.SetParent(null);
                Object.Destroy(tmpObj);

                // 位置と回転を設定する
                model.localPosition = position;
                model.localRotation = rotation;
                return model.gameObject;
            }
            else
            {
                Debug.LogError("モデルの読み込みに失敗しました。");
                return null;
            }
        }

        public static async Task<GameObject> Instantiate(string uuid, Vector3 position, Quaternion rotation, Transform parent)
        {
            var gltf = new GltfImport();
            var response = await gltf.Load(MODEL_URL + uuid);
            if (response)
            {
                // オブジェクトを生成する
                await gltf.InstantiateMainSceneAsync(parent.transform);
                var model = parent.transform.GetChild(0);

                // 位置と回転を設定する
                model.localPosition = position;
                model.localRotation = rotation;
                return model.gameObject;
            }
            else
            {
                Debug.LogError("モデルの読み込みに失敗しました。");
                return null;
            }
        }

        public static async Task<Avatar> GenerateAvater(string uuid, GameObject model)
        {
            var boneNameMap = await LoadHumanBones(AVATER_URL + uuid);
            HumanBone[] humanBones = CreateHumanBones(boneNameMap);
            SkeletonBone[] skeletonBones = GenerateSkeleton(model.transform);

            HumanDescription humanDescription = new HumanDescription
            {
                human = humanBones,
                skeleton = skeletonBones,
            };

            var avatar = AvatarBuilder.BuildHumanAvatar(model, humanDescription);

            if (avatar.isValid && avatar.isHuman)
            {
                return avatar;
            }
            else
            {
                Debug.LogError("アバタービルドに失敗しました。");
                return null;
            }
        }

        private static async Task<Dictionary<string, string>> LoadHumanBones(string url)
        {
            UnityWebRequest req = UnityWebRequest.Get(url);
            await req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                string json = req.downloadHandler.text;
                HumanBoneJsonData jsonData = JsonUtility.FromJson<HumanBoneJsonData>(json);
                Dictionary<string, string> dict = new Dictionary<string, string>();
                foreach (var bone in jsonData.bones)
                {
                    dict[bone.name] = bone.map;
                }

                return dict;
            }
            else
            {
                Debug.LogError("HumanBoneJsonが読み込めませんでした。");
                return null;
            }
        }

        private static HumanBone[] CreateHumanBones(Dictionary<string, string> boneNameMap)
        {
            List<HumanBone> humanBones = new List<HumanBone>();
            foreach (var pair in boneNameMap)
            {
                HumanBone humanBone = new HumanBone
                {
                    humanName = pair.Key,
                    boneName = pair.Value,
                    limit = new HumanLimit { useDefaultValues = true }
                };

                humanBones.Add(humanBone);
            }

            return humanBones.ToArray();
        }

        private static SkeletonBone[] GenerateSkeleton(Transform root)
        {
            if (root == null)
            {
                Debug.LogError("root transformがありません。");
                return null;
            }

            List<SkeletonBone> skeletonBones = new List<SkeletonBone>();
            BuildSkeletonRecursive(root, skeletonBones);
            return skeletonBones.ToArray();
        }

        private static void BuildSkeletonRecursive(Transform current, List<SkeletonBone> skeletonBones)
        {
            SkeletonBone bone = new SkeletonBone
            {
                name = current.name,
                position = current.localPosition,
                rotation = current.localRotation,
                scale = current.localScale
            };

            skeletonBones.Add(bone);

            foreach (Transform child in current)
            {
                BuildSkeletonRecursive(child, skeletonBones);
            }
        }
    }
}
