#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

namespace DeloUlybki.Editor
{
    public sealed class AndroidAppLabel : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string root = Directory.GetParent(path).FullName;
            string strings = Path.Combine(root, "launcher", "src", "main", "res", "values", "strings.xml");
            var document = XDocument.Load(strings);
            var label = document.Root.Elements("string").Single(item => (string)item.Attribute("name") == "app_name");
            label.Value = "Бюро улыбок";
            document.Save(strings);
        }
    }
}
#endif
