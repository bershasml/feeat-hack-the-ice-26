using UnityEngine;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace Ulybograd.DebugTools
{
    public class SaveTest : MonoBehaviour
    {
        //private void Start()
        //{
        //    PlayerData data = SaveService.Load();

        //    Debug.Log("Coins before: " + data.coins);

        //    data.coins += 100;

        //    SaveService.Save(data);

        //    Debug.Log("Coins after: " + data.coins);
        //}

        private void Start()
        {
            SaveService.DeleteSave();
        }
    }
}
