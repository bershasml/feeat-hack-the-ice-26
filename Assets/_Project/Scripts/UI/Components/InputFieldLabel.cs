using TMPro;
using UnityEngine;

namespace DeloUlybki.UI.Components
{
    /// <summary>
    /// Ensures input fields have visible gray labels/placeholders as in the mock.
    /// Attach to the same GameObject as TMP_InputField or assign references.
    /// </summary>
    [RequireComponent(typeof(TMP_InputField))]
    public class InputFieldLabel : MonoBehaviour
    {
        [SerializeField] private string label = "Email";
        [SerializeField] private Color labelColor = new Color(0.6f, 0.6f, 0.6f, 1f);

        private void Reset()
        {
            Apply();
        }

        private void Awake()
        {
            Apply();
        }

        private void OnValidate()
        {
            Apply();
        }

        private void Apply()
        {
            TMP_InputField input = GetComponent<TMP_InputField>();
            if (input == null || input.placeholder == null)
            {
                return;
            }

            TMP_Text placeholderText = input.placeholder as TMP_Text;
            if (placeholderText == null)
            {
                return;
            }

            placeholderText.text = label;
            placeholderText.color = labelColor;
        }
    }
}
