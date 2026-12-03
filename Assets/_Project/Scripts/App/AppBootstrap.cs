using DeloUlybki.Auth;
using DeloUlybki.UI.Navigation;
using Smiles.Mobile;
using Ulybograd.Core;
using UnityEngine;

namespace DeloUlybki.App
{
    public class AppBootstrap : MonoBehaviour
    {
        internal const string GuestSessionKey = "delo_ulybki.guest_session";
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private string welcomeScreenId = "Welcome";
        [SerializeField] private string mainScreenId = "Main";

        public IAuthService Auth { get; private set; }
        private BureauMobileCaseAdapter mobileCase;
        private BureauDestination pendingDestination;

        private void Awake()
        {
            Auth = new LocalAuthStub();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
                mobileCase = new BureauMobileCaseAdapter(GameManager.Instance.FirstCase);

            if (navigator == null)
            {
                Debug.LogError("AppBootstrap: ScreenNavigator is not assigned.");
                return;
            }

            if ((Auth.IsAuthenticated || PlayerPrefs.GetInt(GuestSessionKey, 0) == 1) && navigator.HasScreen(mainScreenId))
            {
                navigator.Show(mainScreenId);
                return;
            }

            navigator.Show(welcomeScreenId);
        }

        private void Update()
        {
            if (navigator == null || navigator.CurrentScreenId == mainScreenId) return;
            if (!BureauMobile.TryTakeDestination(out pendingDestination)) return;
            navigator.Show(mainScreenId);
        }

        public BureauDestination TakePendingDestination()
        {
            BureauDestination destination = pendingDestination;
            pendingDestination = BureauDestination.None;
            return destination;
        }

        public void CloseSession()
        {
            Auth?.Logout();
            PlayerPrefs.DeleteKey(GuestSessionKey);
            PlayerPrefs.Save();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) mobileCase?.Refresh();
        }

        private void OnDestroy() => mobileCase?.Dispose();
    }
}
