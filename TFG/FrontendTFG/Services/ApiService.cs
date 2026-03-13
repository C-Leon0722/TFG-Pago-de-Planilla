using Blazored.LocalStorage;
using FrontendTFG.DTOs.Auth;
using FrontendTFG.DTOs.User;
using Microsoft.AspNetCore.Components;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Http;

namespace FrontendTFG.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private readonly IAccessTokenService _accessTokenService;
        private readonly NavigationManager _navigationManager;
        private readonly ILocalStorageService _localStorage;

        private static readonly SemaphoreSlim _refreshLock = new(1, 1);

        public ApiService(HttpClient httpClient, IAccessTokenService accessTokenService, NavigationManager navigationManager, ILocalStorageService localStorage)
        {
            _httpClient = httpClient;
            _accessTokenService = accessTokenService;
            _navigationManager = navigationManager;
            _localStorage = localStorage;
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

        public async Task<(bool IsSuccess, byte[]? Data, string? FileName, string? ContentType, string? ErrorMessage)> DownloadFileAsync(string apiRequest, CancellationToken cancellationToken = default)
        {
            try
            {
                if (await _accessTokenService.IsAccessTokenExpiredAsync())
                {
                    if (!await RefreshTokenAsync())
                    {
                        await HandleUnauthorizedAsync();
                        return (false, null, null, null, "Sesión expirada. Redirigiendo a login...");
                    }
                }

                var firstTry = await SendDownloadRequestAsync(apiRequest, cancellationToken);
                if (firstTry.IsSuccess)
                    return firstTry;

                if (firstTry.ErrorMessage == "401")
                {
                    if (await RefreshTokenAsync(forceRefresh: true))
                    {
                        var retry = await SendDownloadRequestAsync(apiRequest, cancellationToken);
                        if (retry.IsSuccess)
                            return retry;
                    }

                    await HandleUnauthorizedAsync();
                    return (false, null, null, null, "Sesión expirada. Redirigiendo a login...");
                }

                return firstTry;
            }
            catch (OperationCanceledException)
            {
                return (false, null, null, null, "La solicitud fue cancelada.");
            }
            catch
            {
                return (false, null, null, null, "error, intentalo mas tarde");
            }
        }

        private async Task<(bool IsSuccess, byte[]? Data, string? FileName, string? ContentType, string? ErrorMessage)> SendDownloadRequestAsync(string apiRequest, CancellationToken cancellationToken)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, apiRequest);

            var token = await _accessTokenService.GetAccessTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                if ((int)response.StatusCode == 401)
                    return (false, null, null, null, "401");

                return (false, null, null, null, "error, intentalo mas tarde");
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
                ?? response.Content.Headers.ContentDisposition?.FileName
                ?? "archivo";

            fileName = fileName.Trim('"');
            return (true, bytes, fileName, contentType, null);
        }

        #endregion

        #region Core: Retry Logic

        private async Task<ApiResult<T>> ExecuteWithRetryAsync<T>(HttpMethod method, string endpoint, object? data, CancellationToken cancellationToken, bool isRetry = false)
        {
            try
            {
                if (!isRetry && await _accessTokenService.IsAccessTokenExpiredAsync())
                {
                    if (!await RefreshTokenAsync(forceRefresh: false))
                    {
                        await HandleUnauthorizedAsync();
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
                    if (await RefreshTokenAsync(forceRefresh: true))
                    {
                        return await ExecuteWithRetryAsync<T>(method, endpoint, data, cancellationToken, isRetry: true);
                    }

                    await HandleUnauthorizedAsync();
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

        private async Task<bool> RefreshTokenAsync(bool forceRefresh = false)
        {
            await _refreshLock.WaitAsync();
            try
            {
                if (!forceRefresh && !await _accessTokenService.IsAccessTokenExpiredAsync())
                {
                    return true;
                }

                return await _accessTokenService.RefreshAccessTokenAsync(_httpClient, forceRefresh);
            }
            catch
            {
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
                var refreshToken = await _accessTokenService.GetRefreshTokenAsync();

                var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/logout")
                {
                    Content = string.IsNullOrWhiteSpace(refreshToken)
                        ? null
                        : JsonContent.Create(new RefreshRequestDTO { RefreshToken = refreshToken })
                };

                var token = await _accessTokenService.GetAccessTokenAsync();
                if (!string.IsNullOrWhiteSpace(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await _httpClient.SendAsync(request, cancellationToken);

                return response.IsSuccessStatusCode
                    ? (true, string.Empty)
                    : (false, "Error al cerrar sesión");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
            finally
            {
                await _accessTokenService.RemoveAccessTokenAsync();
                await _accessTokenService.RemoveRefreshTokenAsync();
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
                        await HandleUnauthorizedAsync();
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
                    if ((int)response.StatusCode == 401)
                    {
                        await HandleUnauthorizedAsync();
                    }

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

        private async Task HandleUnauthorizedAsync()
        {
            await _accessTokenService.RemoveAccessTokenAsync();
            await _accessTokenService.RemoveRefreshTokenAsync();
            await _localStorage.RemoveItemAsync("UserInfo");
            _navigationManager.NavigateTo("/login", forceLoad: true);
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