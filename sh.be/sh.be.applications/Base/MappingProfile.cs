using AutoMapper;
using sh.be.applications.Module.Construction.Dtos.DocumentField;
using sh.be.applications.Module.Construction.Dtos.DocumentType;
using sh.be.applications.Module.Construction.Dtos.Project;
using sh.be.applications.Module.Construction.Dtos.ProjectConfig;
using sh.be.applications.Module.Construction.Dtos.QaAssignment;
using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using sh.be.applications.Module.DigitalSignature.Dtos.Template;
using sh.be.applications.Module.Packaging.Dtos.PackageBuild;
using sh.be.applications.Module.Packaging.Dtos.PackageSession;
using sh.be.shared.Constants.Construction;
using sh.be.domain.Module.Construction.DocumentFields.Entities;
using sh.be.domain.Module.Construction.DocumentTypes.Entities;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.domain.Module.DigitalSignature.Entities;
using sh.be.domain.Module.Packaging.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sh.be.applications.Base
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Add your mapping configurations here
            CreateMap<DocumentType, GetListDocumentTypeDto>();
            CreateMap<DocumentType, FindDocumentTypeByIdDto>();
            CreateMap<DocumentType, GetListDocumentTypeDropDownDto>();
            CreateMap<DocumentField, GetListDocumentFieldDto>();
            CreateMap<OutOfEnumField, OutOfEnumFieldDto>();
            CreateMap<DocumentField, FindDocumentFieldByIdDto>();
            CreateMap<DocumentField, GetListDocumentFieldDropDownDto>();
            CreateMap<DocumentField, FieldImportHeaderDto>()
                .ForMember(d => d.Headers, o => o.Ignore());
            CreateMap<Project, FindProjectByIdDto>()
                .ForMember(d => d.IsQaSamplingEnabled, o => o.Ignore())
                .ForMember(d => d.DocumentTypeIds, o => o.Ignore())
                .ForMember(d => d.MyProgresses, o => o.Ignore())
                .ForMember(d => d.ViewerRoles, o => o.Ignore());
            CreateMap<Project, GetListProjectDropDownDto>();
            // Chỉ che secret đang có giá trị, để FE phân biệt "đã lưu" với dòng rỗng
            CreateMap<ProjectConfig, GetListProjectConfigDto>()
                .ForMember(d => d.Value, o => o.MapFrom(s => ProjectConfigConst.SECRET_NAMES.Contains(s.Name) && !string.IsNullOrWhiteSpace(s.Value)
                    ? ProjectConfigConst.MASKED_VALUE : s.Value));
            CreateMap<ProjectConfig, FindProjectConfigByIdDto>()
                .ForMember(d => d.Value, o => o.MapFrom(s => ProjectConfigConst.SECRET_NAMES.Contains(s.Name) && !string.IsNullOrWhiteSpace(s.Value)
                    ? ProjectConfigConst.MASKED_VALUE : s.Value));
            CreateMap<QaSamplingConfig, ViewQaSamplingConfigDto>()
                .ForMember(d => d.IsDefault, o => o.MapFrom(s => s.Id == 0));
            CreateMap<Template, GetListTemplateDto>()
                .ForMember(d => d.CreatedByName, o => o.Ignore());
            CreateMap<Template, FindTemplateByIdDto>()
                .ForMember(d => d.Positions, o => o.Ignore());
            CreateMap<TemplatePosition, TemplatePositionDto>();
            CreateMap<SigningBatch, FindSigningBatchByIdDto>();
            CreateMap<SigningBatchFile, GetListSigningBatchFileDto>();
            CreateMap<SigningBatch, SigningBatchProgressDto>();
            CreateMap<Template, PdfSigningOptionsDto>()
                .ForMember(dest => dest.StampImage, opt => opt.Ignore())
                .ForMember(dest => dest.WetSignatureImage, opt => opt.Ignore())
                .ForMember(dest => dest.Positions, opt => opt.Ignore());
            CreateMap<TemplatePosition, PdfSigningPositionDto>();
            CreateMap<PackageSession, PackageSessionProgressDto>()
                .ForMember(d => d.BackgroundTaskId, o => o.Ignore())
                .ForMember(d => d.BackgroundTaskStatus, o => o.Ignore());
            CreateMap<PackageSession, ViewPackageSessionResultDto>()
                .ForMember(d => d.Dossiers, o => o.Ignore())
                .ForMember(d => d.Excels, o => o.Ignore());
            CreateMap<PackageDossier, GetListPackageDossierDto>();
            CreateMap<PackageDocument, GetListPackageDocumentDto>();
            CreateMap<PackageSession, PackageBuildProgressDto>()
                .ForMember(d => d.BackgroundTaskId, o => o.Ignore())
                .ForMember(d => d.BackgroundTaskStatus, o => o.Ignore());
            CreateMap<PackageDossier, GetListPackageBuildDto>()
                .ForMember(d => d.DownloadUrl, o => o.Ignore());
        }
    }
}
