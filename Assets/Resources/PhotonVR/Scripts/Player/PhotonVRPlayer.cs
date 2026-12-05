using System;
using System.Collections.Generic;
using UnityEngine;

using Photon.Pun;

using TMPro;

using Photon.VR.Cosmetics;

namespace Photon.VR.Player
{
    public class PhotonVRPlayer : MonoBehaviourPun
    {
        [Header("Objects")]
        public Transform Head;
        public Transform Body;
        public Transform LeftHand;
        public Transform RightHand;

        [Header("Colour")]
        [Tooltip("The renderers that will get the colour of the player applied to them (Skinned or normal mesh renderers)")]
        public List<Renderer> ColourObjects;

        [Tooltip("Names of the materials that get coloured, exactly as shown in the Inspector (e.g. Flesh, PlayerFur). Leave EMPTY to colour every material on the renderers.")]
        public List<string> ColourMaterialNames = new List<string>();

        [Tooltip("Removes the main texture from the coloured materials so the colour shows fully. Use this if the texture is so dark that tinting does nothing.")]
        public bool ClearTextureOnColoured = false;

        [Tooltip("Logs every material and shader on the colour renderers to the Console, to help find the right names.")]
        public bool DebugMaterials = false;

        [Header("Cosmetics Parents")]
        public Transform HeadCosmetics;
        public Transform FaceCosmetics;
        public Transform BodyCosmetics;
        public Transform LeftHandCosmetics;
        public Transform RightHandCosmetics;

        [Header("Other")]
        public TextMeshPro NameText;
        public bool HideLocalPlayer = true;

        private void Awake()
        {
            if (photonView.IsMine)
            {
                PhotonVRManager.Manager.LocalPlayer = this;
                if (HideLocalPlayer)
                {
                    Head.gameObject.SetActive(false);
                    Body.gameObject.SetActive(false);
                    RightHand.gameObject.SetActive(false);
                    LeftHand.gameObject.SetActive(false);
                    NameText.gameObject.SetActive(false);
                }
            }

            // It will delete automatically when you leave the room
            DontDestroyOnLoad(gameObject);

            _RefreshPlayerValues();
        }

        private void Update()
        {
            if (photonView.IsMine)
            {
                Head.transform.position = PhotonVRManager.Manager.Head.transform.position;
                Head.transform.rotation = PhotonVRManager.Manager.Head.transform.rotation;

                RightHand.transform.position = PhotonVRManager.Manager.RightHand.transform.position;
                RightHand.transform.rotation = PhotonVRManager.Manager.RightHand.transform.rotation;

                LeftHand.transform.position = PhotonVRManager.Manager.LeftHand.transform.position;
                LeftHand.transform.rotation = PhotonVRManager.Manager.LeftHand.transform.rotation;
            }
        }

        public void RefreshPlayerValues() => photonView.RPC("RPCRefreshPlayerValues", RpcTarget.All);

        [PunRPC]
        private void RPCRefreshPlayerValues()
        {
            _RefreshPlayerValues();
        }

        // Material names get " (Instance)" appended once Unity instances them, so strip that before comparing
        private static string CleanName(string matName)
        {
            return matName.Replace(" (Instance)", "").Trim();
        }

        private bool ShouldColour(Material mat)
        {
            // Empty list = colour everything
            if (ColourMaterialNames == null || ColourMaterialNames.Count == 0)
                return true;

            string clean = CleanName(mat.name);
            foreach (string wanted in ColourMaterialNames)
            {
                if (string.Equals(clean, wanted.Trim(), StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void ApplyColour(Color playerColour)
        {
            foreach (Renderer renderer in ColourObjects)
            {
                if (renderer == null) continue;

                Material[] mats = renderer.materials; // instanced copies

                for (int i = 0; i < mats.Length; i++)
                {
                    Material mat = mats[i];
                    if (mat == null) continue;

                    if (DebugMaterials)
                        Debug.Log($"[Colour] {renderer.name} slot {i}: '{CleanName(mat.name)}' | shader: {mat.shader.name} | will colour: {ShouldColour(mat)}");

                    if (!ShouldColour(mat)) continue;

                    // Built-in pipeline / most shaders
                    if (mat.HasProperty("_Color"))
                        mat.SetColor("_Color", playerColour);

                    // URP / HDRP shaders
                    if (mat.HasProperty("_BaseColor"))
                        mat.SetColor("_BaseColor", playerColour);

                    if (ClearTextureOnColoured)
                    {
                        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);
                        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
                    }
                }

                // Assign the edited copies back to the renderer
                renderer.materials = mats;
            }
        }

        private void _RefreshPlayerValues()
        {
            // Name
            if (NameText != null)
                NameText.text = photonView.Owner.NickName;

            // Colour
            Color playerColour = JsonUtility.FromJson<Color>((string)photonView.Owner.CustomProperties["Colour"]);
            ApplyColour(playerColour);

            // Cosmetics - it's a little ugly to look at
            PhotonVRCosmeticsData cosmetics = JsonUtility.FromJson<PhotonVRCosmeticsData>((string)photonView.Owner.CustomProperties["Cosmetics"]);
            if(HeadCosmetics != null)
                foreach (Transform cos in HeadCosmetics)
                    if (cos.name != cosmetics.Head)
                        cos.gameObject.SetActive(false);
                    else
                        cos.gameObject.SetActive(true);
            if (BodyCosmetics != null)
                foreach (Transform cos in BodyCosmetics.transform)
                    if (cos.name != cosmetics.Body)
                        cos.gameObject.SetActive(false);
                    else
                        cos.gameObject.SetActive(true);
            if (FaceCosmetics != null)
                foreach (Transform cos in FaceCosmetics.transform)
                    if (cos.name != cosmetics.Face)
                        cos.gameObject.SetActive(false);
                    else
                        cos.gameObject.SetActive(true);
            if (LeftHandCosmetics != null)
                foreach (Transform cos in LeftHandCosmetics.transform)
                    if (cos.name != cosmetics.LeftHand)
                        cos.gameObject.SetActive(false);
                    else
                        cos.gameObject.SetActive(true);
            if (RightHandCosmetics != null)
                foreach (Transform cos in RightHandCosmetics.transform)
                    if (cos.name != cosmetics.RightHand)
                        cos.gameObject.SetActive(false);
                    else
                        cos.gameObject.SetActive(true);
        }
    }
}