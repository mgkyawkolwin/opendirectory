using FluentValidation;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Application.Services;

public sealed class BusinessReportService(
    IBusinessReportRepository reports,
    IBusinessRepository businesses,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<SubmitBusinessReportRequest> validator) : IBusinessReportService
{
    public async Task<BusinessReportSubmittedDto> SubmitAsync(string businessId, SubmitBusinessReportRequest request, CancellationToken ct)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
        await validator.ValidateAndThrowAsync(request, ct);

        var business = await businesses.GetByIdAsync(businessId, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business not found.");

        var report = new BusinessReport
        {
            BusinessId = business.Id,
            UserId = userId,
            ReportType = request.ReportType,
            Name = request.Name.NullIfBlank(),
            Email = request.Email.NullIfBlank(),
            Phone = request.Phone.NullIfBlank(),
            Message = request.Message.NullIfBlank(),
            Status = BusinessReportStatus.Pending
        };

        reports.Add(report);
        await unitOfWork.SaveChangesAsync(ct);
        return new BusinessReportSubmittedDto(report.Id, report.CreatedAt);
    }
}
