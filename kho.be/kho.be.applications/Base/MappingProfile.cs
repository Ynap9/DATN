using AutoMapper;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using kho.be.applications.Module.Packaging.Dtos.PackageBuild;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.domain.Module.DigitalSignature.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.DigitalSignature;

namespace kho.be.applications.Base
{
    // Map entity → DTO khai ở đây khi module cần; 
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<SigningBatch, FindSigningBatchByIdDto>()
                .ForMember(dest => dest.SkippedFiles, opt => opt.Ignore());
            CreateMap<SigningBatchFile, GetListSigningBatchFileDto>();
            CreateMap<SigningBatch, SigningBatchProgressDto>()
                .ForMember(dest => dest.IsRunning, opt => opt.Ignore());
            CreateMap<Template, PdfSigningOptionsDto>()
                .ForMember(dest => dest.IsArchive, opt => opt.MapFrom(src => src.Kind == TemplateConst.KIND_ARCHIVE))
                .ForMember(dest => dest.IsCopy, opt => opt.MapFrom(src => src.Kind == TemplateConst.KIND_COPY))
                .ForMember(dest => dest.StampImage, opt => opt.Ignore())
                .ForMember(dest => dest.WetSignatureImage, opt => opt.Ignore())
                .ForMember(dest => dest.Positions, opt => opt.Ignore());
            CreateMap<TemplatePosition, PdfSigningPositionDto>();
            CreateMap<PackageSession, PackageSessionProgressDto>()
                .ForMember(dest => dest.BackgroundTaskId, opt => opt.Ignore())
                .ForMember(dest => dest.BackgroundTaskStatus, opt => opt.Ignore());
            CreateMap<PackageSession, ViewPackageSessionResultDto>()
                .ForMember(dest => dest.Dossiers, opt => opt.Ignore())
                .ForMember(dest => dest.Excels, opt => opt.Ignore());
            CreateMap<PackageDossier, GetListPackageDossierDto>();
            CreateMap<PackageDocument, GetListPackageDocumentDto>();
            CreateMap<PackageSession, PackageBuildProgressDto>()
                .ForMember(dest => dest.BackgroundTaskId, opt => opt.Ignore())
                .ForMember(dest => dest.BackgroundTaskStatus, opt => opt.Ignore());
            CreateMap<PackageDossier, GetListPackageBuildDto>()
                .ForMember(dest => dest.DownloadUrl, opt => opt.Ignore());
        }
    }
}
