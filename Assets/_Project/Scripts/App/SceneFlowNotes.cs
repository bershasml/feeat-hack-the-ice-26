// Scene wiring notes for Unity Editor (no runtime logic).
//
// Recommended App.unity structure:
// Canvas
//   WelcomePanel      (WelcomeScreenController)
//     LogoPlaceholder (Image)
//     StarPlaceholder (Image)
//     Title "Улыбоград" (TMP_Text)
//     Slogan "Твой мир\nначинается с улыбки" (TMP_Text)
//     Button "Войти" (primary green)
//     Button "Зарегистрироваться" (outline green)
//   RegisterPanel     (AuthScreenController, Mode=Register)
//     BackButton
//     Title "Регистрация"
//     Subtitle "Создавай свой мир\nв Улыбограде"
//     EmailInput (TMP_InputField + InputFieldLabel label="Email")
//     PasswordInput (TMP_InputField + InputFieldLabel label="Password", contentType=Password)
//     SubmitButton "Продолжить"
//     Divider
//     SecondaryButton "Уже есть аккаунт? Войти" (blue outline)
//   LoginPanel        (AuthScreenController, Mode=Login)
//     Copy of RegisterPanel layout
//     Title "Вход" (or keep as agreed by design)
//     SubmitButton "Войти"
//     SecondaryButton "Зарегистрироваться" / back to register
//   MainPanel         (MainScreenController + MainHudView)
//     HUD texts: coins, energy, xp, rank
//     LogoutButton (dev)
//
// App object:
//   AppBootstrap + ScreenNavigator
//   ScreenNavigator screens: Welcome/Register/Login/Main -> panel roots
//
// Existing logic integration:
//   Place legacy GameManager prefab/object in bootstrap flow so MainHudView can bind.
//   LocalAuthStub is used by default; replace behind IAuthService when real auth is ready.
