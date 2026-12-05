using API_DDD.Application.Services.Users;
using API_DDD.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API_DDD.Controllers;

[ApiController]
[Authorize]
[Route("api/users/me/personal-data")]
public sealed class PersonalDataController : ControllerBase
{
    private readonly UpdatePersonalDataHandler _handler;

    public PersonalDataController(UpdatePersonalDataHandler handler) => _handler = handler;

    [HttpPut]
    public async Task<IActionResult> Update(UpdatePersonalDataRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdatePersonalDataCommand(User.GetUserId(), request.Phone, request.BirthDate, request.Cpf);
        await _handler.HandleAsync(command, cancellationToken);
        return NoContent();
    }
}

public sealed record UpdatePersonalDataRequest(string? Phone, DateOnly? BirthDate, string? Cpf);