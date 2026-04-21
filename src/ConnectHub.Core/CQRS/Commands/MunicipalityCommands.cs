using ConnectHub.Core.Dtos;
using ConnectHub.Database;
using ConnectHub.Database.Entities;
using MediatR;

namespace ConnectHub.Core.CQRS.Commands;

public sealed record CreateMunicipalityCommand(CreateMunicipalityDto Dto) : IRequest<MunicipalityDto>;

public sealed class CreateMunicipalityHandler(IConnectHubContext db)
    : IRequestHandler<CreateMunicipalityCommand, MunicipalityDto>
{
    public async Task<MunicipalityDto> Handle(CreateMunicipalityCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        var m = new Municipality { Name = dto.Name, Code = dto.Code, ContactEmail = dto.ContactEmail };
        db.Municipalities.Add(m);
        await db.SaveChangesAsync(ct);
        return new MunicipalityDto(m.Id, m.Name, m.Code, m.ContactEmail, m.IsActive);
    }
}
