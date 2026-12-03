using System;
using System.Text;
using TMPro;
using UnityEngine;

namespace DeloUlybki.UI.Components
{
    /// <summary>
    /// Автоформат телефона: пользователь вводит цифры, поле само делает +7 (924) 167-43-03.
    /// Вешается на объект с TMP_InputField.
    /// </summary>
    [RequireComponent(typeof(TMP_InputField))]
    public class PhoneMaskInput : MonoBehaviour
    {
        private const int MaxDigits = 10; // без кода страны 7

        private TMP_InputField _input;

        private void Awake()
        {
            _input = GetComponent<TMP_InputField>();
            _input.onValueChanged.AddListener(OnChanged);
        }

        private void OnDestroy()
        {
            if (_input != null) _input.onValueChanged.RemoveListener(OnChanged);
        }

        private void OnChanged(string raw)
        {
            string formatted = Format(raw);
            if (formatted == raw) return;

            _input.SetTextWithoutNotify(formatted);
            _input.caretPosition = formatted.Length;
        }

        // "9241674303" -> "+7 (924) 167-43-03"; пустой ввод -> пустая строка
        public static string Format(string raw)
        {
            var digits = new StringBuilder();
            foreach (char c in raw ?? string.Empty)
            {
                if (char.IsDigit(c)) digits.Append(c);
            }

            string d = digits.ToString();

            // Если код страны напечатан (7 или 8 в начале), убираем его
            if (d.Length > 0 && (d[0] == '7' || d[0] == '8')) d = d.Substring(1);
            if (d.Length > MaxDigits) d = d.Substring(0, MaxDigits);
            if (d.Length == 0) return string.Empty;

            var sb = new StringBuilder("+7 (");
            sb.Append(Part(d, 0, 3));
            if (d.Length > 3) sb.Append(") ").Append(Part(d, 3, 3));
            if (d.Length > 6) sb.Append('-').Append(Part(d, 6, 2));
            if (d.Length > 8) sb.Append('-').Append(Part(d, 8, 2));
            return sb.ToString();
        }

        private static string Part(string s, int start, int length)
        {
            if (start >= s.Length) return string.Empty;
            return s.Substring(start, Math.Min(length, s.Length - start));
        }
    }
}