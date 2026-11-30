using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Authentication.PlayerAccounts;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    internal sealed class AccountSettingsView : IDisposable
    {
        private const string GuestIdKey = "BoosterHero.GuestId";
        private const string RememberAccountKey = "BoosterHero.RememberPlayerAccount";
        private const string ConfigurationRequired = "이 빌드의 구글 로그인 설정이 필요합니다.";

        private readonly Label _type;
        private readonly Label _id;
        private readonly Label _status;
        private readonly Button _copy;
        private readonly Button _accountAction;
        private readonly string _guestId;
        private TaskCompletionSource<string> _browserSignIn;
        private bool _busy;
        private bool _cancelSignIn;

        public AccountSettingsView(VisualElement root)
        {
            _type = root.Q<Label>("settings-account-type");
            _id = root.Q<Label>("settings-account-id");
            _status = root.Q<Label>("settings-account-status");
            _copy = root.Q<Button>("settings-copy-id");
            _accountAction = root.Q<Button>("settings-account-action");
            _guestId = PlayerPrefs.GetString(GuestIdKey);
            if (string.IsNullOrEmpty(_guestId))
            {
                _guestId = "G-" + Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(GuestIdKey, _guestId);
                PlayerPrefs.Save();
            }

            _copy.clicked += CopyId;
            _accountAction.clicked += OnAccountAction;
            Refresh();
        }

        private static IAuthenticationService Auth =>
            UnityServices.State == ServicesInitializationState.Initialized ? AuthenticationService.Instance : null;
        private bool IsSignedIn => Auth?.IsAuthorized == true;
        private string PlayerId => IsSignedIn ? Auth.PlayerId : _guestId;

        public async void Open()
        {
            Refresh();
            if (_busy || IsSignedIn || PlayerPrefs.GetInt(RememberAccountKey, 0) == 0) return;
            _busy = true;
            Refresh("계정을 불러오는 중…");
            try
            {
                await UnityServices.InitializeAsync();
                if (Auth.SessionTokenExists)
                    await Auth.SignInAnonymouslyAsync(new SignInOptions { CreateAccount = false });
                else
                    RememberAccount(false);
                _status.text = string.Empty;
            }
            catch (RequestFailedException)
            {
                _status.text = "계정을 불러오지 못했습니다. 다시 로그인해 주세요.";
            }
            catch (Exception exception)
            {
                _status.text = "계정을 불러오지 못했습니다.";
                Debug.LogException(exception);
            }
            finally
            {
                _busy = false;
                Refresh(_status.text);
            }
        }

        public void Close()
        {
            _cancelSignIn = true;
            _browserSignIn?.TrySetCanceled();
        }

        public void Dispose()
        {
            Close();
            _copy.clicked -= CopyId;
            _accountAction.clicked -= OnAccountAction;
        }

        private void CopyId()
        {
            GUIUtility.systemCopyBuffer = PlayerId;
            _status.text = "플레이어 ID를 복사했습니다.";
        }

        private async void OnAccountAction()
        {
            if (_browserSignIn != null)
            {
                Close();
                return;
            }
            if (_busy) return;
            if (IsSignedIn)
            {
                Auth.SignOut(true);
                RememberAccount(false);
                Refresh("게스트로 돌아왔습니다.");
                return;
            }

            _busy = true;
            _cancelSignIn = false;
            Refresh("로그인을 준비하는 중…");
            try
            {
                await UnityServices.InitializeAsync();
                if (_cancelSignIn) throw new OperationCanceledException();
                string token = await SignInInBrowser();
                try
                {
                    if (_cancelSignIn) throw new OperationCanceledException();
                    Refresh("계정을 연결하는 중…");
                    await Auth.SignInWithUnityAsync(token);
                }
                finally { PlayerAccountService.Instance.SignOut(); }
                RememberAccount(true);
                _status.text = "로그인했습니다.";
            }
            catch (OperationCanceledException)
            {
                _status.text = "로그인을 취소했습니다.";
            }
            catch (RequestFailedException exception)
            {
                _status.text = exception.ErrorCode == PlayerAccountsErrorCodes.MissingClientId
                    ? ConfigurationRequired
                    : "로그인하지 못했습니다. 연결을 확인하고 다시 시도해 주세요.";
            }
            catch (ServicesInitializationException)
            {
                _status.text = ConfigurationRequired;
            }
            catch (Exception exception)
            {
                _status.text = "로그인하지 못했습니다.";
                Debug.LogException(exception);
            }
            finally
            {
                _busy = false;
                Refresh(_status.text);
            }
        }

        private async Task<string> SignInInBrowser()
        {
            var browser = PlayerAccountService.Instance;
            if (browser.IsSignedIn) browser.SignOut();
            var result = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            void OnSignedIn() => result.TrySetResult(browser.AccessToken);
            void OnFailed(RequestFailedException error) => result.TrySetException(error);

            _browserSignIn = result;
            browser.SignedIn += OnSignedIn;
            browser.SignInFailed += OnFailed;
            try
            {
                Refresh("브라우저에서 Google을 선택해 로그인하세요.");
                try { await browser.StartSignInAsync(); }
                catch (RequestFailedException exception) { result.TrySetException(exception); }
                return await result.Task;
            }
            finally
            {
                browser.SignedIn -= OnSignedIn;
                browser.SignInFailed -= OnFailed;
                _browserSignIn = null;
                if (!result.Task.IsCompletedSuccessfully) browser.SignOut();
            }
        }

        private void Refresh(string status = "")
        {
            _type.text = IsSignedIn ? "연동 계정" : "게스트";
            _id.text = "ID  " + PlayerId;
            _status.text = status;
            _copy.SetEnabled(!_busy);
            _accountAction.SetEnabled(!_busy || _browserSignIn != null);
            _accountAction.text = _browserSignIn != null ? "로그인 취소" : IsSignedIn ? "게스트로 전환" : "Google 로그인";
        }

        private static void RememberAccount(bool remember)
        {
            PlayerPrefs.SetInt(RememberAccountKey, remember ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
