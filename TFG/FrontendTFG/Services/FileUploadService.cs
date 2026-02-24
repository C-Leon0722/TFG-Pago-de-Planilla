using Microsoft.AspNetCore.Components.Forms;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace FrontendTFG.Services
{
    public class FileUploadService
    {
        private readonly ApiService _apiService;
        private readonly IAccessTokenService _accessTokenService;
        private readonly HttpClient _httpClient;
        private const long MaxFileSize = 200 * 1024 * 1024; // 200MB
        private static readonly string[] AllowedContentTypes = { "application/pdf", "image/jpeg", "image/png" };

        public FileUploadService(
            ApiService apiService,
            IAccessTokenService accessTokenService,
            HttpClient httpClient)
        {
            _apiService = apiService;
            _accessTokenService = accessTokenService;
            _httpClient = httpClient;
        }

        ///// <summary>
        ///// Valida un archivo antes de subirlo
        ///// </summary>
        //public (bool IsValid, string ErrorMessage) ValidateFile(IBrowserFile file)
        //{
        //    if (file == null)
        //    {
        //        return (false, "No se ha seleccionado ningún archivo");
        //    }

        //    // Validar tamaño
        //    if (file.Size > MaxFileSize)
        //    {
        //        return (false, $"El archivo es demasiado grande. Tamaño máximo permitido: {MaxFileSize / 1024 / 1024}MB");
        //    }

        //    // Validar tipo de contenido
        //    if (!AllowedContentTypes.Contains(file.ContentType))
        //    {
        //        return (false, $"Tipo de archivo no permitido. Formatos permitidos: PDF, JPEG, PNG");
        //    }

        //    return (true, string.Empty);
        //}

        ///// <summary>
        ///// Sube un archivo al servidor usando el endpoint POST de FormEntry
        ///// </summary>
        //public async Task<ServiceResult<FileRecordDTO>> UploadFileAsync(
        //    IBrowserFile file,
        //    Guid formEntryUuid,
        //    CancellationToken cancellationToken = default)
        //{
        //    try
        //    {
        //        // Validar archivo
        //        var (isValid, errorMessage) = ValidateFile(file);
        //        if (!isValid)
        //        {
        //            return ServiceResult<FileRecordDTO>.Failure(errorMessage);
        //        }

        //        // Crear el contenido multipart
        //        using var content = new MultipartFormDataContent();

        //        // Leer el archivo
        //        var fileStream = file.OpenReadStream(MaxFileSize, cancellationToken);
        //        var streamContent = new StreamContent(fileStream);
        //        streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);

        //        // Agregar el archivo al contenido con el nombre 'file' requerido por el endpoint
        //        content.Add(streamContent, "file", file.Name);

        //        var result = await SendAuthenticatedMultipartAsync<FileRecordDTO>(
        //            HttpMethod.Post,
        //            $"api/form-entries/{formEntryUuid}/file",
        //            content,
        //            cancellationToken);

        //        return result;
        //    }
        //    catch (OperationCanceledException)
        //    {
        //        return ServiceResult<FileRecordDTO>.Failure("La subida del archivo fue cancelada");
        //    }
        //    catch (Exception ex)
        //    {
        //        return ServiceResult<FileRecordDTO>.Failure($"Error inesperado: {ex.Message}");
        //    }
        //}

        ///// <summary>
        ///// Reemplaza un archivo existente usando el endpoint PUT
        ///// </summary>
        //public async Task<ServiceResult<FileRecordDTO>> ReplaceFileAsync(
        //    IBrowserFile file,
        //    Guid formEntryUuid,
        //    CancellationToken cancellationToken = default)
        //{
        //    try
        //    {
        //        var (isValid, errorMessage) = ValidateFile(file);
        //        if (!isValid)
        //        {
        //            return ServiceResult<FileRecordDTO>.Failure(errorMessage);
        //        }

        //        using var content = new MultipartFormDataContent();
        //        var fileStream = file.OpenReadStream(MaxFileSize, cancellationToken);
        //        var streamContent = new StreamContent(fileStream);
        //        streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
        //        content.Add(streamContent, "file", file.Name);

        //        var result = await SendAuthenticatedMultipartAsync<FileRecordDTO>(
        //            HttpMethod.Put,
        //            $"api/form-entries/{formEntryUuid}/file",
        //            content,
        //            cancellationToken);

        //        return result;
        //    }
        //    catch (Exception ex)
        //    {
        //        return ServiceResult<FileRecordDTO>.Failure($"Error inesperado: {ex.Message}");
        //    }
        //}

        ///// <summary>
        ///// Obtiene metadata del archivo asociado a un FormEntry
        ///// </summary>
        //public async Task<ServiceResult<FileRecordDTO>> GetFileMetadataAsync(
        //    Guid formEntryUuid,
        //    CancellationToken cancellationToken = default)
        //{
        //    try
        //    {
        //        var result = await _apiService.GetApiDataAsync<FileRecordDTO>(
        //            $"api/form-entries/{formEntryUuid}/file",
        //            cancellationToken);

        //        if (result.IsSuccess)
        //        {
        //            return ServiceResult<FileRecordDTO>.Success(result.Data);
        //        }
        //        else if (result.StatusCode == 404)
        //        {
        //            return ServiceResult<FileRecordDTO>.Success(null);
        //        }
        //        else
        //        {
        //            return ServiceResult<FileRecordDTO>.Failure(result.ErrorMessage ?? "Error al obtener metadata");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        return ServiceResult<FileRecordDTO>.Failure($"Error inesperado: {ex.Message}");
        //    }
        //}

        ///// <summary>
        ///// Descarga el archivo asociado a un FormEntry
        ///// </summary>
        //public async Task<DownloadResult> DownloadFileAsync(
        //    Guid formEntryUuid,
        //    string? expectedFileName = null,
        //    CancellationToken cancellationToken = default)
        //{
        //    try
        //    {
        //        var result = await SendAuthenticatedDownloadAsync(
        //            $"api/form-entries/{formEntryUuid}/file/download",
        //            expectedFileName,
        //            cancellationToken);

        //        return result;
        //    }
        //    catch (Exception ex)
        //    {
        //        return new DownloadResult
        //        {
        //            IsSuccess = false,
        //            ErrorMessage = $"Error inesperado: {ex.Message}"
        //        };
        //    }
        //}

        ///// <summary>
        ///// Elimina un archivo del FormEntry (soft-delete)
        ///// </summary>
        //public async Task<(bool IsSuccess, string ErrorMessage)> DeleteFileAsync(
        //    Guid formEntryUuid,
        //    CancellationToken cancellationToken = default)
        //{
        //    try
        //    {
        //        var (isSuccess, errorMessage) = await _apiService.DeleteApiDataAsync(
        //            $"api/form-entries/{formEntryUuid}/file",
        //            cancellationToken);

        //        return (isSuccess, errorMessage);
        //    }
        //    catch (Exception ex)
        //    {
        //        return (false, $"Error inesperado: {ex.Message}");
        //    }
        //}

        //private async Task<ServiceResult<T>> SendAuthenticatedMultipartAsync<T>(
        //    HttpMethod method,
        //    string endpoint,
        //    MultipartFormDataContent content,
        //    CancellationToken cancellationToken)
        //{
        //    if (await _accessTokenService.IsAccessTokenExpiredAsync())
        //    {
        //        return ServiceResult<T>.Failure("Token expirado. Por favor, recargue la página.");
        //    }

        //    var request = new HttpRequestMessage(method, endpoint)
        //    {
        //        Content = content
        //    };

        //    var accessToken = await _accessTokenService.GetAccessTokenAsync();
        //    if (!string.IsNullOrEmpty(accessToken))
        //    {
        //        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        //    }

        //    request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);

        //    var response = await _httpClient.SendAsync(request, cancellationToken);

        //    if (response.IsSuccessStatusCode)
        //    {
        //        var result = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
        //        return ServiceResult<T>.Success(result);
        //    }
        //    else
        //    {
        //        var errorResponse = await response.Content.ReadAsStringAsync(cancellationToken);
        //        return ServiceResult<T>.Failure($"Error: {response.StatusCode} - {errorResponse}");
        //    }
        //}

        //private async Task<DownloadResult> SendAuthenticatedDownloadAsync(
        //    string endpoint,
        //    string? expectedFileName,
        //    CancellationToken cancellationToken)
        //{
        //    if (await _accessTokenService.IsAccessTokenExpiredAsync())
        //    {
        //        return new DownloadResult
        //        {
        //            IsSuccess = false,
        //            ErrorMessage = "Token expirado. Por favor, recargue la página."
        //        };
        //    }

        //    var request = new HttpRequestMessage(HttpMethod.Get, endpoint);

        //    var accessToken = await _accessTokenService.GetAccessTokenAsync();
        //    if (!string.IsNullOrEmpty(accessToken))
        //    {
        //        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        //    }

        //    request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);

        //    var response = await _httpClient.SendAsync(request, cancellationToken);

        //    if (response.IsSuccessStatusCode)
        //    {
        //        var fileBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        //        var fileName = GetFileNameFromHeaders(response) ?? expectedFileName ?? "archivo_descargado";

        //        return new DownloadResult
        //        {
        //            IsSuccess = true,
        //            FileBytes = fileBytes,
        //            FileName = fileName,
        //            ContentType = response.Content.Headers.ContentType?.MediaType
        //        };
        //    }
        //    else
        //    {
        //        var errorResponse = await response.Content.ReadAsStringAsync(cancellationToken);
        //        return new DownloadResult
        //        {
        //            IsSuccess = false,
        //            ErrorMessage = $"Error al descargar el archivo: {response.StatusCode} - {errorResponse}"
        //        };
        //    }
        //}

        //private string? GetFileNameFromHeaders(HttpResponseMessage response)
        //{
        //    if (response.Content.Headers.ContentDisposition?.FileName != null)
        //    {
        //        return response.Content.Headers.ContentDisposition.FileName.Trim('"');
        //    }
        //    return null;
        //}

        //#region Helper Classes

        ///// <summary>
        ///// Clase genérica para resultados de operaciones de servicio
        ///// </summary>
        //public class ServiceResult<T>
        //{
        //    public bool IsSuccess { get; set; }
        //    public T? Data { get; set; }
        //    public string? ErrorMessage { get; set; }

        //    public static ServiceResult<T> Success(T? data) => new()
        //    {
        //        IsSuccess = true,
        //        Data = data
        //    };

        //    public static ServiceResult<T> Failure(string errorMessage) => new()
        //    {
        //        IsSuccess = false,
        //        ErrorMessage = errorMessage
        //    };
        //}

        ///// <summary>
        ///// Resultado específico para descargas (mantiene bytes en memoria)
        ///// </summary>
        //public class DownloadResult
        //{
        //    public bool IsSuccess { get; set; }
        //    public byte[]? FileBytes { get; set; }
        //    public string? FileName { get; set; }
        //    public string? ContentType { get; set; }
        //    public string? ErrorMessage { get; set; }
        //}

        //#endregion
    }
}
