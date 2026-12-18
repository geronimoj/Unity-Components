using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

namespace VFlame.Localization
{
    /// <summary>
    /// A wrapper and serializable class for text to be displayed in UI
    /// </summary>
    [Serializable]
    public struct LocalizedText : ISerializationCallbackReceiver
    {
        public static Func<string, string, string> GetLocalizedText;
        public static Func<string> GetCurrentLanguageCode;

        private static StringBuilder builder;

        public enum BuildMethod
        {
            /// <summary>
            /// Processes the text as a single entry
            /// </summary>
            Singleton = 0,
            /// <summary>
            /// Processes and concatenates each string segment.
            /// </summary>
            /// <remarks>
            /// This is for use where you need to display text & numbers in the same field. Can have some inconsistencies with other languages due to your local language not
            /// formatting 1:1 with other languages. Each piece of the concatenated string is localized separately.
            /// </remarks>
            Concatenate = 1,
            /// <summary>
            /// Proccesses and formats the text.
            /// </summary>
            /// <remarks>
            /// This is for use where you need to display text & numbers in the same field. Can have some inconsistencies with other languages due to your local language not
            /// formatting 1:1 with other languages. Each piece of the concatenated string is localized separately.
            /// </remarks>
            Format = 2,
        }

        [JsonIgnore]
        private BuildMethod method;
        [JsonIgnore]
        private TranslatableText[] originalSegments;
        [JsonProperty("text")]
        [SerializeField] string originalText;
        [JsonIgnore]
        private string localizedText;
        [JsonIgnore]
        private string localizedLanguage;

        [JsonIgnore]
        public string Original => originalText;

        [JsonIgnore]
        public string Localized
        {
            get
            {
                if (!IsValid)
                    return originalText;

                // If the language has changed, re-localize the text
                string languageCode = CurrentLanguage();
                if (localizedText == null || localizedLanguage != languageCode)
                {
                    localizedLanguage = languageCode;
                    localizedText = Localize(method, originalSegments);
                }

                // If localization was successful, return localization, otherwise default to originalText
                return localizedText ?? originalText;
            }
        }

        [JsonIgnore]
        public bool IsValid => originalText != null;

        public LocalizedText(params string[] texts)
        {
            method = BuildMethod.Singleton;
            originalSegments = null;
            originalText = null;
            localizedText = null;
            localizedLanguage = null;
        }

        public LocalizedText(params TranslatableText[] texts)
        {
            method = BuildMethod.Singleton;
            originalSegments = texts;
            originalText = null;
            localizedText = null;
            localizedLanguage = null;
        }

        private string Localize(BuildMethod method, TranslatableText[] texts)
        {
            // If texts are undefined, return empty so we get a successful translation
            if (texts == null || texts.Length == 0)
                return string.Empty;

            bool translated = true;
            bool partialTranslated = false;
            string localized = null;

            switch (method)
            {
                case BuildMethod.Singleton:
                    translated = Localize(texts[0], out localized);
                    break;

                case BuildMethod.Format:
                    PoolList<string> formatted = PoolList<string>.Get(texts.Length - 1);

                    bool success = Localize(texts[0], out string format);
                    translated &= success;
                    partialTranslated |= success;

                    for (int i = 1; i < texts.Length; i++)
                    {
                        success = Localize(texts[i], out string segment);
                        translated &= success;
                        partialTranslated |= success;

                        formatted.Add(segment);
                    }

                    localized = string.Format(format, formatted);
                    formatted.Release();
                    break;

                case BuildMethod.Concatenate:
                    builder ??= new StringBuilder(100);
                    builder.Clear();

                    for (int i = 0; i < texts.Length; i++)
                    {
                        success = Localize(texts[i], out string segment);
                        translated &= success;
                        partialTranslated |= success;

                        builder.Append(segment);
                    }

                    localized = builder.ToString();
                    break;
            }

            // If we failed to even get a partial translation, assume failure.
            if (!translated && !partialTranslated)
                return null;

            return localized;
        }

        private bool Localize(TranslatableText original, out string localized)
        {
            // If original is just empty space, assume success
            if (original.text.IsNullOrEmpty() || original.isTranslatable)
            {
                localized = original.text;
                return true;
            }

            if (GetLocalizedText == null)
            {
                Debug.LogError("[TRANSLATION] Function GetLocalizedText is not defined! Cannot translate text. Set at LocalizedText.GetLocalizedText");
                localized = original.text;
                return false;
            }

            // Try get the localized phrase. If it returns null, assume the text failed to localize or localization is being processed.
            localized = GetLocalizedText(original.text, localizedLanguage);

            if (localized.IsNullOrEmpty())
            {   // Revert to original on failure so that something is still displayed.
                localized = original.text;
                return false;
            }

            return true;
        }

        private string CurrentLanguage()
        {
            if (GetCurrentLanguageCode == null)
            {
                Debug.LogError("[TRANSLATION] Function GetCurrentLanguageCode is not defined! Set at LocalizedText.GetCurrentLanguage");
                return string.Empty;
            }

            return GetCurrentLanguageCode();
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                return;

            // Force the system to localize the text when deserializing. This way, in editor, all texts get processed &/or queued for localization when
            // loaded into memory. Makes it easier to track down translated texts.
            _ = Localized;
#endif
        }
    }

    public struct TranslatableText
    {
        public string text;
        public bool isTranslatable;
    }
}