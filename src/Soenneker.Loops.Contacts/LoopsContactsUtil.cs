using Microsoft.Extensions.Logging;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;
using Soenneker.Loops.ClientUtil.Abstract;
using Soenneker.Loops.Contacts.Abstract;
using Soenneker.Loops.OpenApiClient;
using Soenneker.Loops.OpenApiClient.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Loops.Contacts;

/// <inheritdoc cref="ILoopsContactsUtil" />
public sealed class LoopsContactsUtil : ILoopsContactsUtil
{
    private static readonly Action<ILogger, string?, Exception?> _logCreateFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to create contact in Loops.so for email {Email}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to update contact in Loops.so for email {Email}");

    private static readonly Action<ILogger, string?, Exception?> _logFindFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to find contact in Loops.so for email {Email}");

    private static readonly Action<ILogger, string?, Exception?> _logDeleteFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to delete contact in Loops.so for email {Email}");

    private readonly ILoopsClientUtil _loopsClientUtil;
    private readonly ILogger<LoopsContactsUtil> _logger;

    public LoopsContactsUtil(ILoopsClientUtil loopsClientUtil, ILogger<LoopsContactsUtil> logger)
    {
        _loopsClientUtil = loopsClientUtil;
        _logger = logger;
    }

    public async ValueTask<string> Create(string email, string? firstName = null, string? lastName = null, bool subscribed = true, string? userGroup = null,
        string? userId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            LoopsOpenApiClient client = await _loopsClientUtil.Get(cancellationToken).NoSync();

            var request = new ContactRequest
            {
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                Subscribed = subscribed,
                UserGroup = userGroup,
                UserId = userId
            };

            ContactSuccessResponse? response = await client.V1.Contacts.Create.PostAsync(request, null, cancellationToken).NoSync();
            return response?.Id ?? throw new InvalidOperationException("Loops did not return an ID for the created contact.");
        }
        catch (Exception ex)
        {
            _logCreateFailed(_logger, email, ex);
            throw;
        }
    }

    public async ValueTask<string> Update(string email, string? firstName = null, string? lastName = null, bool? subscribed = null, string? userGroup = null,
        string? userId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            LoopsOpenApiClient client = await _loopsClientUtil.Get(cancellationToken).NoSync();

            var request = new ContactUpdateRequest
            {
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                Subscribed = subscribed,
                UserGroup = userGroup,
                UserId = userId
            };

            ContactSuccessResponse? response = await client.V1.Contacts.Update.PutAsync(request, null, cancellationToken).NoSync();
            return response?.Id ?? throw new InvalidOperationException("Loops did not return an ID for the updated contact.");
        }
        catch (Exception ex)
        {
            _logUpdateFailed(_logger, email, ex);
            throw;
        }
    }

    public async ValueTask<string?> Find(string email, CancellationToken cancellationToken = default)
    {
        try
        {
            LoopsOpenApiClient client = await _loopsClientUtil.Get(cancellationToken).NoSync();

            List<Contact>? response = await client.V1.Contacts.Find.GetAsync(options => { options.QueryParameters.Email = email; }, cancellationToken).NoSync();
            return response is { Count: > 0 } ? response[0]?.Id : null;
        }
        catch (Exception ex)
        {
            _logFindFailed(_logger, email, ex);
            throw;
        }
    }

    public async ValueTask<bool> Delete(string email, CancellationToken cancellationToken = default)
    {
        try
        {
            LoopsOpenApiClient client = await _loopsClientUtil.Get(cancellationToken).NoSync();

            var request = new ContactDeleteRequest {Email = email};

            ContactDeleteResponse? response = await client.V1.Contacts.DeletePath.PostAsync(request, null, cancellationToken).NoSync();
            return response?.Success ?? false;
        }
        catch (Exception ex)
        {
            _logDeleteFailed(_logger, email, ex);
            throw;
        }
    }
}
