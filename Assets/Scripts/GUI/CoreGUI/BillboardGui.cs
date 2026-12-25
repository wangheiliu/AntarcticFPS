using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.GUI.CoreFeatures
{
    public interface IBillboardGui
    {
        void CalculatePanelMaxWidthAndMaxHeight();
        bool IsCameraFacingPrompt();
    }
    [RequireComponent(typeof(PanelRenderer))]
    public class BillboardGui : MonoBehaviour, IBillboardGui
    {
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        [Header("Important")]
        [SerializeField] protected Camera playerCamera;
        [SerializeField] protected PanelRenderer document;

        [Header("UI Settings")]
        [SerializeField] protected float visibilityDistance = 10f;

        private float maxWidth;
        private float maxHeight;

        private Vector3 viewPos;

        void Awake()
        {
            maxWidth = document.worldSpaceSize.x;
            maxHeight = document.worldSpaceSize.y;
        }

        // Update is called once per frame
        void Update()
        {
            CalculatePanelMaxWidthAndMaxHeight();
            transform.rotation = Quaternion.LookRotation(playerCamera.transform.forward);

            if (IsCameraFacingPrompt() && CalculateDistance())
            {
                document.enabled = true;
            } else
            {
                document.enabled = false;
            }
        }

        public bool IsCameraFacingPrompt()
        {
            viewPos = playerCamera.WorldToViewportPoint(document.transform.position);

            bool isInBounds = viewPos.x >= 0 && viewPos.x <= 1 && viewPos.y >= 0 && viewPos.y <= 1 && viewPos.z > 0;
            if (!isInBounds) return false;

            if (Physics.Linecast(playerCamera.transform.position, document.bounds.center, out RaycastHit hit))
            {
                if (hit.transform == document.transform)
                {
                    return true;
                }
                return false;
            }

            return true;
        }

        public void CalculatePanelMaxWidthAndMaxHeight()
        {
            float distance = (playerCamera.transform.position - document.bounds.center).sqrMagnitude;
            float scale = Mathf.Max(distance, 0.01f) * document.worldSpaceSize.x / playerCamera.pixelWidth; //change transform scale, use Matf.Clamp01, based on how big the UI is
            //Debug.Log($"Scale of UI is: {scale}");
            scale = Mathf.Clamp(scale, 0.5f, 1f);
            transform.localScale = Vector3.one * scale;
        }

        protected bool CalculateDistance()
        {
            Vector3 distance = playerCamera.transform.position - transform.position;
            float magnitude = distance.sqrMagnitude;

            if (magnitude < (visibilityDistance * visibilityDistance))
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}

