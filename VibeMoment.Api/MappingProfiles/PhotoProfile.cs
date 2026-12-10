using AutoMapper;
using VibeMoment.Api.Models.Requests.Photo;
using VibeMoment.Api.Models.Responses;
using VibeMoment.BusinessLogic.DTOs.Photo;
using VibeMoment.Infrastructure.Database.Entities;

namespace VibeMoment.Api.MappingProfiles;

public class PhotoProfile : Profile
{
    public PhotoProfile()
    {
        CreateMap<UploadPhotoRequest, UploadPhotoDto>();

        CreateMap<UpdatePhotoRequest, UpdatePhotoDto>();

        CreateMap<UpdatePhotoDto, Photo>().ForMember(x => x.AddedAt, opt => opt.Ignore());

        CreateMap<UploadPhotoDto, Photo>();
        CreateMap<Photo, PhotoDto>();

        CreateMap<PhotoDto, PhotoResponse>().ForMember(x => x.ContentUrl, opt => opt.Ignore());
        
        CreateMap<PhotosQueryRequest, PhotosQueryDto>();
    }
}