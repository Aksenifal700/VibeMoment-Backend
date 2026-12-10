using Microsoft.Extensions.Logging;
using VibeMoment.BusinessLogic.DTOs.Common;
using VibeMoment.BusinessLogic.DTOs.Photo;
using VibeMoment.BusinessLogic.Exceptions;
using VibeMoment.BusinessLogic.Helpers;
using VibeMoment.BusinessLogic.Interfaces.Repositories;
using VibeMoment.BusinessLogic.Interfaces.Services;

namespace VibeMoment.BusinessLogic.Services;

public class PhotoService : IPhotoService
{
    private const int EDIT_LIMIT_HOURS = 1;

    private readonly IPhotoRepository _photoRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<PhotoService> _logger;

    public PhotoService(IPhotoRepository photoRepository, IFileStorageService fileStorageService, ILogger<PhotoService> logger)
    {
        _photoRepository = photoRepository;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }
    
    public async Task<PhotoDto> GetPhotoAsync(Guid id)
    {
        var photo = await _photoRepository.GetByIdAsync(id);
        if (photo is null)
            throw new NotFoundException("Photo not found"); 
        
        return photo;
    }
    
    public async Task<PhotoDto> UploadPhotoAsync(UploadPhotoDto dto, Stream content)
    {
        var header = new byte[ImageFormatDetector.HeaderSize];
        int read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        
        var detectedType = ImageFormatDetector.DetectContentType(header.AsSpan(0, read));

        if (detectedType is null)
            throw new BusinessLogicException("Only JPEG and PNG images are allowed.");
        
        content.Position = 0;
        
        string blobName = $"photos-{Guid.NewGuid()}";
        
        string savedBlobName = await _fileStorageService.UploadAsync(
            content,
            blobName,
            detectedType);
        
        dto.BlobName = savedBlobName;
        
        try
        {
            return await _photoRepository.SaveAsync(dto);
        }
        catch 
        {
            try
            {
                await _fileStorageService.DeleteAsync(savedBlobName);
            }
            catch(Exception cleanupException)
            {
                _logger.LogError(cleanupException, "Failed to clean up blob {BlobName} after saving photo failed",
                    savedBlobName);
            }

            throw;
        }
    }

    public async Task<FileContentDto> GetPhotoContentAsync(Guid photoId)
    {
       var photo = await _photoRepository.GetByIdAsync(photoId);
       if(photo is null)
           throw new NotFoundException("Photo not found");

       if (!string.IsNullOrWhiteSpace(photo.BlobName))
       {
           var file = await _fileStorageService.DownloadAsync(photo.BlobName);
           
           if (file.ContentType is not ("image/jpeg" or "image/png"))
               return new FileContentDto
               {
                   Content = file.Content,
                   ContentType =  "application/octet-stream"
               };
           
           return file;
       }
       
       var data = photo.Data;
       
       if (photo.Data is null || photo.Data.Length == 0)
           throw new NotFoundException("Photo content not found");
       
       var contentType = ImageFormatDetector.DetectContentType(data)
                         ?? "application/octet-stream";
       
       return new FileContentDto
       {
           Content = new MemoryStream(data, writable: false),
           ContentType = contentType
       };
       
    }

    public async Task<PhotoDto> UpdatePhotoAsync(UpdatePhotoDto dto, Guid currentUserId)
    {
        var photo = await _photoRepository.GetByIdAsync(dto.Id);
        if (photo is null)
           throw new NotFoundException("Photo not found");
        
        if (photo.UserId != currentUserId)
            throw new ForbiddenAccessException("You do not have permission to access this resource.");


        if ((DateTime.UtcNow - photo.AddedAt).TotalHours >= EDIT_LIMIT_HOURS)
        {
            throw new BusinessLogicException($"Cannot edit photo after {EDIT_LIMIT_HOURS} hours");
        }

        dto.UpdatedAt = DateTime.UtcNow;
        return await _photoRepository.UpdateAsync(dto);
    }

    public async Task DeletePhotoAsync(Guid id, Guid currentUserId)
    {
        var photo = await _photoRepository.GetByIdAsync(id);
        if (photo is null)
            throw new NotFoundException("Photo not found"); 
        
        if(photo.UserId != currentUserId)
            throw new ForbiddenAccessException("You do not have permission to access this resource.");
        
        await _photoRepository.DeleteAsync(id);
        
        if (!string.IsNullOrWhiteSpace(photo.BlobName))
        {
            try
            {
                await _fileStorageService.DeleteAsync(photo.BlobName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete blob {BlobName}", photo.BlobName);
            }
            
        }
        
    }

    public async Task<PageResult<PhotoDto>> GetPhotosByUserIdAsync(PhotosQueryDto queryDto)
    {
      return await _photoRepository.GetByUserIdAsync(queryDto);
    }
}