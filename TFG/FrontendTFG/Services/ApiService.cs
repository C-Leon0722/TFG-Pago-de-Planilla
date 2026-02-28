using FrontendTFG.DTOs.Auth;
using FrontendTFG.DTOs.User;
using Microsoft.AspNetCore.Components;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace FrontendTFG.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private readonly IAccessTokenService _accessTokenService;
        private readonly NavigationManager _navigationManager;

        private static bool _isRefreshing;
        private static readonly SemaphoreSlim _refreshLock = new(1, 1);

        public ApiService(HttpClient httpClient, IAccessTokenService accessTokenService, NavigationManager navigationManager)
        {
            _httpClient = httpClient;
            _accessTokenService = accessTokenService;
            _navigationManager = navigationManager;
        }

        #region CRUD Genérico con Retry Automático

        public async Task<ApiResult<T>> GetApiDataAsync<T>(string apiRequest, CancellationToken cancellationToken = default)
            => await ExecuteWithRetryAsync<T>(HttpMethod.Get, apiRequest, null, cancellationToken);

        public async Task<ApiResult<T>> PostApiDataAsync<T>(string apiRequest, object data, CancellationToken cancellationToken = default)
            => await ExecuteWithRetryAsync<T>(HttpMethod.Post, apiRequest, data, cancellationToken);

        public async Task<ApiResult<T>> PutApiDataAsync<T>(string apiRequest, object data, CancellationToken cancellationToken = default)
            => await ExecuteWithRetryAsync<T>(HttpMethod.Put, apiRequest, data, cancellationToken);

        public async Task<ApiResult<T>> PatchApiDataAsync<T>(string apiRequest, CancellationToken cancellationToken = default)
            => await ExecuteWithRetryAsync<T>(HttpMethod.Patch, apiRequest, new { }, cancellationToken);

        public async Task<(bool, string)> DeleteApiDataAsync(string apiRequest, CancellationToken cancellationToken = default)
        {
            var result = await ExecuteWithRetryAsync<object>(HttpMethod.Delete, apiRequest, null, cancellationToken);
            return (result.IsSuccess, result.ErrorMessage ?? string.Empty);
        }

        #endregion

        #region Core: Retry Logic

        private async Task<ApiResult<T>> ExecuteWithRetryAsync<T>(HttpMethod method, string endpoint, object? data, CancellationToken cancellationToken, bool isRetry = false)
        {
            try
            {
                if (!isRetry && await _accessTokenService.IsAccessTokenExpiredAsync())
                {
                    if (!await RefreshTokenAsync())
                    {
                        _navigationManager.NavigateTo("/login", forceLoad: true);
                        return new ApiResult<T>
                        {
                            IsSuccess = false,
                            ErrorMessage = "Sesión expirada. Redirigiendo a login...",
                            StatusCode = 401
                        };
                    }
                }

                var result = await SendRequestAsync<T>(method, endpoint, data, cancellationToken);

                if (result.StatusCode == 401 && !isRetry)
                {
                    if (await RefreshTokenAsync())
                    {
                        return await ExecuteWithRetryAsync<T>(method, endpoint, data, cancellationToken, isRetry: true);
                    }

                    _navigationManager.NavigateTo("/login", forceLoad: true);
                    return new ApiResult<T>
                    {
                        IsSuccess = false,
                        ErrorMessage = "Sesión expirada. Redirigiendo a login...",
                        StatusCode = 401
                    };
                }

                return result;
            }
            catch (OperationCanceledException)
            {
                return new ApiResult<T>
                {
                    IsSuccess = false,
                    ErrorMessage = "La solicitud fue cancelada.",
                    StatusCode = 0
                };
            }
            catch (Exception ex)
            {
                return new ApiResult<T>
                {
                    IsSuccess = false,
                    ErrorMessage = $"Excepción: {ex.Message}",
                    StatusCode = 0
                };
            }
        }

        private async Task<ApiResult<T>> SendRequestAsync<T>(HttpMethod method, string endpoint, object? data, CancellationToken cancellationToken)
        {
            var request = new HttpRequestMessage(method, endpoint);

            var token = await _accessTokenService.GetAccessTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            if (data is not null && (method == HttpMethod.Post || method == HttpMethod.Put || method == HttpMethod.Patch))
            {
                request.Content = JsonContent.Create(data);
            }

            var response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorResponse = await response.Content.ReadAsStringAsync(cancellationToken);
                return new ApiResult<T>
                {
                    IsSuccess = false,
                    ErrorMessage = string.IsNullOrEmpty(errorResponse) ? $"Error: {response.StatusCode}" : errorResponse,
                    StatusCode = (int)response.StatusCode
                };
            }

            T? resultData = default;
            var contentType = response.Content.Headers.ContentType?.MediaType;
            if (contentType == "application/json" && response.Content.Headers.ContentLength > 0)
            {
                resultData = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
            }

            return new ApiResult<T>
            {
                IsSuccess = true,
                Data = resultData,
                StatusCode = (int)response.StatusCode
            };
        }

        private async Task<bool> RefreshTokenAsync()
        {
            await _refreshLock.WaitAsync();
            try
            {
                if (!await _accessTokenService.IsAccessTokenExpiredAsync())
                {
                    return true;
                }

                if (_isRefreshing)
                {
                    return false;
                }

                _isRefreshing = true;
                var success = await _accessTokenService.RefreshAccessTokenAsync(_httpClient);
                _isRefreshing = false;
                return success;
            }
            catch
            {
                _isRefreshing = false;
                return false;
            }
            finally
            {
                _refreshLock.Release();
            }
        }

        #endregion

        #region Login y Logout

        public async Task<ApiResult<LoginResponse>> LoginAsync(string email, string password)
        {
            try
            {
                await _accessTokenService.RemoveAccessTokenAsync();
                await _accessTokenService.RemoveRefreshTokenAsync();

                var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/login")
                {
                    Content = JsonContent.Create(new LoginDTO { Email = email, Password = password })
                };

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    var errorText = await response.Content.ReadAsStringAsync();
                    return new ApiResult<LoginResponse>
                    {
                        IsSuccess = false,
                        ErrorMessage = string.IsNullOrWhiteSpace(errorText) ? "Error al iniciar sesión" : errorText,
                        StatusCode = (int)response.StatusCode
                    };
                }

                var loginResponse = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (loginResponse is null || string.IsNullOrWhiteSpace(loginResponse.AccessToken))
                {
                    return new ApiResult<LoginResponse>
                    {
                        IsSuccess = false,
                        ErrorMessage = "Respuesta de login inválida",
                        StatusCode = 0
                    };
                }

                await _accessTokenService.SetAccessTokenAsync(loginResponse.AccessToken, loginResponse.AccessTokenExpiration);
                await _accessTokenService.SetRefreshTokenAsync(loginResponse.RefreshToken);

                return new ApiResult<LoginResponse>
                {
                    IsSuccess = true,
                    Data = loginResponse,
                    StatusCode = 200
                };
            }
            catch (Exception ex)
            {
                return new ApiResult<LoginResponse>
                {
                    IsSuccess = false,
                    ErrorMessage = $"Excepción: {ex.Message}",
                    StatusCode = 0
                };
            }
        }

        public async Task<(bool, string)> Logout(CancellationToken cancellationToken = default)
        {
            try
            {
                var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/logout");

                var token = await _accessTokenService.GetAccessTokenAsync();
                if (!string.IsNullOrWhiteSpace(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await _httpClient.SendAsync(request, cancellationToken);

                await _accessTokenService.RemoveAccessTokenAsync();
                await _accessTokenService.RemoveRefreshTokenAsync();

                return response.IsSuccessStatusCode
                    ? (true, string.Empty)
                    : (false, "Error al cerrar sesión");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<UserBasicInformation?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (await _accessTokenService.IsAccessTokenExpiredAsync())
                {
                    var refreshed = await RefreshTokenAsync();
                    if (!refreshed)
                    {
                        return null;
                    }
                }

                var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
                var token = await _accessTokenService.GetAccessTokenAsync();
                if (!string.IsNullOrWhiteSpace(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await _httpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                return await response.Content.ReadFromJsonAsync<UserBasicInformation>(cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting current user: {ex.Message}");
                return null;
            }
        }

        #endregion

        #region Models

        public class ErrorMessage
        {
            public bool Success { get; set; }
            public string Message { get; set; } = string.Empty;
        }

        public class ApiResult<T>
        {
            public bool IsSuccess { get; set; }
            public T? Data { get; set; }
            public string? ErrorMessage { get; set; }
            public int StatusCode { get; set; }
        }

        #endregion
    }
}