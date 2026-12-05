using System.Net;
using System.Text.Json;
using Meshmakers.Common.Shared;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects.ApiErrors;
using Meshmakers.Octo.ConstructionKit.Contracts;
using Microsoft.Extensions.Options;
using RestSharp;

namespace Meshmakers.Octo.Sdk.ServiceClient.IdentityServices;

/// <summary>
///     Implementation of the identity services client.
/// </summary>
public class IdentityServicesClient : ServiceClient, IIdentityServicesClient
{
    /// <summary>
    ///     Constructor
    /// </summary>
    /// <param name="serviceClientOptions">Options for configuration of the client proxy.</param>
    /// <param name="identityAccessToken">The access token management object</param>
    public IdentityServicesClient(IOptions<IdentityServiceClientOptions> serviceClientOptions,
        IIdentityServiceClientAccessToken identityAccessToken)
        : this(serviceClientOptions.Value, identityAccessToken)
    {
    }

    /// <summary>
    ///     Constructor
    /// </summary>
    /// <param name="serviceClientOptions">Options for configuration of the client proxy.</param>
    /// <param name="identityAccessToken">The access token management object</param>
    public IdentityServicesClient(IdentityServiceClientOptions serviceClientOptions,
        IIdentityServiceClientAccessToken identityAccessToken)
        : base(serviceClientOptions, identityAccessToken)
    {
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IdentityProviderDto>> GetIdentityProviders()
    {
        var request = new RestRequest("identityProviders");

        var response = await Client.ExecuteAsync<IdentityProvidersResult>(request);
        ValidateResponse(response);

        return response.Data?.IdentityProviders ?? new List<IdentityProviderDto>();
    }

    /// <inheritdoc />
    public async Task<IdentityProviderDto> GetIdentityProvider(OctoObjectId rtId)
    {
        var request = new RestRequest("identityProviders/{rtId}");
        request.AddUrlSegment("rtId", rtId);

        var response = await Client.ExecuteAsync<IdentityProviderDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateIdentityProvider)]
    public async Task CreateIdentityProvider(IdentityProviderDto identityProvider)
    {
        var request = new RestRequest("identityProviders", Method.Post);
        request.AddJsonBody(identityProvider);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateIdentityProvider)]
    public async Task UpdateIdentityProvider(OctoObjectId rtId, IdentityProviderDto identityProvider)
    {
        var request = new RestRequest("identityProviders/{rtId}", Method.Put);
        request.AddUrlSegment("rtId", rtId);
        request.AddJsonBody(identityProvider);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteIdentityProvider)]
    public async Task DeleteIdentityProvider(OctoObjectId rtId)
    {
        var request = new RestRequest("identityProviders/{rtId}", Method.Delete);
        request.AddUrlSegment("rtId", rtId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }


    /// <inheritdoc />
    public async Task<IEnumerable<ClientDto>> GetClients()
    {
        var request = new RestRequest("clients");

        var response = await Client.ExecuteAsync<List<ClientDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<ClientDto>();
    }

    /// <inheritdoc />
    public async Task<ClientDto> GetClient(string clientId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("clients/{id}");
        request.AddUrlSegment("id", clientId);

        var response = await Client.ExecuteAsync<ClientDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateClient)]
    public async Task CreateClient(ClientDto client)
    {
        var request = new RestRequest("clients", Method.Post);
        request.AddJsonBody(client);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateClient)]
    public async Task UpdateClient(string clientId, ClientDto client)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("clients/{id}", Method.Put);
        request.AddUrlSegment("id", clientId);
        request.AddJsonBody(client);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteClient)]
    public async Task DeleteClient(string clientId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("clients/{id}", Method.Delete);
        request.AddUrlSegment("id", clientId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<UserDto>> GetUsers()
    {
        var request = new RestRequest("users");

        var response = await Client.ExecuteAsync<List<UserDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<UserDto>();
    }

    /// <inheritdoc />
    public async Task<UserDto> GetUserByNameEmailOrId(string userNameOrEMailAddress)
    {
        var request = new RestRequest($"users/{userNameOrEMailAddress}");

        var response = await Client.ExecuteAsync<UserDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(UserMethodObsoleteMessages.AddRoleToUser)]
    public async Task AddRoleToUser(string userNameOrEMailAddress, string roleId)
    {
        var request = new RestRequest($"users/{userNameOrEMailAddress}/roles/{roleId}", Method.Put);

        var response = await Client.ExecuteAsync(request);

        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(UserMethodObsoleteMessages.RemoveRoleFromUser)]
    public async Task RemoveRoleFromUser(string userNameOrEMailAddress, string roleId)
    {
        var request = new RestRequest($"users/{userNameOrEMailAddress}/roles/{roleId}", Method.Delete);

        var response = await Client.ExecuteAsync(request);

        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetClientDirectRoles(string clientId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("clients/{id}/roles");
        request.AddUrlSegment("id", clientId);

        var response = await Client.ExecuteAsync<List<string>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<string>();
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateClientRoles)]
    public async Task UpdateClientRoles(string clientId, List<string> roleIds)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("clients/{id}/roles", Method.Put);
        request.AddUrlSegment("id", clientId);
        request.AddJsonBody(roleIds);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.AddRoleToClient)]
    public async Task AddRoleToClient(string clientId, string roleName)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);
        ArgumentValidation.ValidateString(nameof(roleName), roleName);

        var request = new RestRequest("clients/{id}/roles/{roleName}", Method.Put);
        request.AddUrlSegment("id", clientId);
        request.AddUrlSegment("roleName", roleName);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.RemoveRoleFromClient)]
    public async Task RemoveRoleFromClient(string clientId, string roleName)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);
        ArgumentValidation.ValidateString(nameof(roleName), roleName);

        var request = new RestRequest("clients/{id}/roles/{roleName}", Method.Delete);
        request.AddUrlSegment("id", clientId);
        request.AddUrlSegment("roleName", roleName);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(UserMethodObsoleteMessages.CreateUser)]
    public async Task CreateUser(UserDto userDto)
    {
        var request = new RestRequest("users", Method.Post);
        request.AddJsonBody(userDto);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task UpdateUser(string userName, UserDto userDto)
    {
        ArgumentValidation.ValidateString(nameof(userName), userName);

        var request = new RestRequest("users/{userName}", Method.Put);
        request.AddUrlSegment("userName", userName);
        request.AddJsonBody(userDto);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task DeleteUser(string userName)
    {
        ArgumentValidation.ValidateString(nameof(userName), userName);

        var request = new RestRequest("users/{userName}", Method.Delete);
        request.AddUrlSegment("userName", userName);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(UserMethodObsoleteMessages.ResetPassword)]
    public async Task ResetPassword(string userName, string password)
    {
        ArgumentValidation.ValidateString(nameof(userName), userName);
        ArgumentValidation.ValidateString(nameof(password), password);

        // The password travels only in the body: the identity service refuses it as a query parameter (AB#8008).
        var request = new RestRequest("users/ResetPassword", Method.Post);
        request.AddJsonBody(new UserPasswordResetDto { UserName = userName, Password = password });

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<UserSessionRevocationResultDto> RevokeUserSessions(string userName)
    {
        ArgumentValidation.ValidateString(nameof(userName), userName);

        var request = new RestRequest("users/{userName}/revokeSessions", Method.Post);
        request.AddUrlSegment("userName", userName);

        var response = await Client.ExecuteAsync<UserSessionRevocationResultDto>(request);
        ValidateResponse(response);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<ShadowUserSessionRevocationResultDto> RevokeShadowUserSessions(bool dryRun)
    {
        var request = new RestRequest("users/revokeSessions", Method.Post);
        request.AddQueryParameter("scope", "shadowUsers");
        request.AddQueryParameter("dryRun", dryRun ? "true" : "false");

        var response = await Client.ExecuteAsync<ShadowUserSessionRevocationResultDto>(request);
        ValidateResponse(response);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<RoleDto> GetRoleByName(string roleName)
    {
        ArgumentValidation.ValidateString(nameof(roleName), roleName);

        var request = new RestRequest("roles/names/{roleName}");
        request.AddUrlSegment("roleName", roleName);

        var response = await Client.ExecuteAsync<RoleDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<RoleDto>> GetRoles()
    {
        var request = new RestRequest("roles");

        var response = await Client.ExecuteAsync<List<RoleDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<RoleDto>();
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateRole)]
    public async Task CreateRole(RoleDto roleDto)
    {
        var request = new RestRequest("roles", Method.Post);
        request.AddJsonBody(roleDto);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateRole)]
    public async Task UpdateRole(string roleName, RoleDto roleDto)
    {
        ArgumentValidation.ValidateString(nameof(roleName), roleName);

        var request = new RestRequest("roles/{roleName}", Method.Put);
        request.AddUrlSegment("roleName", roleName);
        request.AddJsonBody(roleDto);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteRole)]
    public async Task DeleteRole(string roleName)
    {
        ArgumentValidation.ValidateString(nameof(roleName), roleName);

        var request = new RestRequest("roles/{roleName}", Method.Delete);
        request.AddUrlSegment("roleName", roleName);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ApiScopeDto>> GetApiScopes()
    {
        var request = new RestRequest("apiScopes");

        var response = await Client.ExecuteAsync<List<ApiScopeDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<ApiScopeDto>();
    }

    /// <inheritdoc />
    public async Task<ApiScopeDto> GetApiScope(string name)
    {
        ArgumentValidation.ValidateString(nameof(name), name);

        var request = new RestRequest("apiScopes/{name}");
        request.AddUrlSegment("name", name);

        var response = await Client.ExecuteAsync<ApiScopeDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteScope)]
    public async Task DeleteScope(string name)
    {
        ArgumentValidation.ValidateString(nameof(name), name);

        var request = new RestRequest("apiScopes/{name}", Method.Delete);
        request.AddUrlSegment("name", name);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateApiScope)]
    public async Task UpdateApiScope(string name, ApiScopeDto scopeDto)
    {
        ArgumentValidation.ValidateString(nameof(name), name);

        var request = new RestRequest("apiScopes/{name}", Method.Put);
        request.AddUrlSegment("name", name);
        request.AddJsonBody(scopeDto);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateApiScope)]
    public async Task CreateApiScope(ApiScopeDto apiScopeDto)
    {
        var request = new RestRequest("apiScopes", Method.Post);
        request.AddJsonBody(apiScopeDto);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteApiSecretClient)]
    public async Task DeleteApiSecretClient(string clientId, string secretValue)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);
        ArgumentValidation.ValidateString(nameof(secretValue), secretValue);

        // The stored value travels in the body, never in the URL path (AB#8008).
        var request = new RestRequest("apiSecrets/client/{clientId}/delete", Method.Post);
        request.AddUrlSegment("clientId", clientId);
        request.AddJsonBody(SecretReference(secretValue));

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteApiSecretApiResource)]
    public async Task DeleteApiSecretApiResource(string apiResourceName, string secretValue)
    {
        ArgumentValidation.ValidateString(nameof(apiResourceName), apiResourceName);
        ArgumentValidation.ValidateString(nameof(secretValue), secretValue);

        var request = new RestRequest("apiSecrets/apiResource/{apiResourceName}/delete", Method.Post);
        request.AddUrlSegment("apiResourceName", apiResourceName);
        request.AddJsonBody(SecretReference(secretValue));

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ApiSecretDto>> GetApiSecretsForClient(string clientId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("apiSecrets/client/{clientId}");
        request.AddUrlSegment("clientId", clientId);

        var response = await Client.ExecuteAsync<List<ApiSecretDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<ApiSecretDto>();
    }

    /// <inheritdoc />
    public async Task<ApiSecretDto> GetApiSecretForClient(string clientId, string secretValue)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);
        ArgumentValidation.ValidateString(nameof(secretValue), secretValue);

        var request = new RestRequest("apiSecrets/client/{clientId}/lookup", Method.Post);
        request.AddUrlSegment("clientId", clientId);
        request.AddJsonBody(SecretReference(secretValue));

        var response = await Client.ExecuteAsync<ApiSecretDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ApiSecretDto>> GetApiSecretsForApiResource(string apiResourceName)
    {
        ArgumentValidation.ValidateString(nameof(apiResourceName), apiResourceName);

        var request = new RestRequest("apiSecrets/apiResource/{apiResourceName}");
        request.AddUrlSegment("apiResourceName", apiResourceName);

        var response = await Client.ExecuteAsync<List<ApiSecretDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<ApiSecretDto>();
    }

    /// <inheritdoc />
    public async Task<ApiSecretDto> GetApiSecretForApiResource(string apiResourceName, string secretValue)
    {
        ArgumentValidation.ValidateString(nameof(apiResourceName), apiResourceName);
        ArgumentValidation.ValidateString(nameof(secretValue), secretValue);

        var request = new RestRequest("apiSecrets/apiResource/{apiResourceName}/lookup", Method.Post);
        request.AddUrlSegment("apiResourceName", apiResourceName);
        request.AddJsonBody(SecretReference(secretValue));

        var response = await Client.ExecuteAsync<ApiSecretDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateApiSecretForClient)]
    public async Task<ApiSecretDto> CreateApiSecretForClient(string clientId, ApiSecretDto apiSecretDto)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("apiSecrets/client/{clientId}", Method.Post);
        request.AddUrlSegment("clientId", clientId);
        request.AddJsonBody(apiSecretDto);

        var response = await Client.ExecutePostAsync<ApiSecretDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateApiSecretForApiResource)]
    public async Task<ApiSecretDto> CreateApiSecretForApiResource(string apiResourceName, ApiSecretDto apiSecretDto)
    {
        ArgumentValidation.ValidateString(nameof(apiResourceName), apiResourceName);

        var request = new RestRequest("apiSecrets/apiResource/{apiResourceName}", Method.Post);
        request.AddUrlSegment("apiResourceName", apiResourceName);
        request.AddJsonBody(apiSecretDto);

        var response = await Client.ExecutePostAsync<ApiSecretDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateApiSecretClient)]
    public async Task UpdateApiSecretClient(string clientId, ApiSecretDto apiSecretDto)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("apiSecrets/client/{clientId}", Method.Put);
        request.AddUrlSegment("clientId", clientId);
        request.AddJsonBody(apiSecretDto);

        // ExecuteAsync, not ExecutePostAsync: the latter forces POST, which is the create endpoint (AB#8008).
        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateApiSecretApiResource)]
    public async Task UpdateApiSecretApiResource(string apiResourceName, ApiSecretDto apiSecretDto)
    {
        ArgumentValidation.ValidateString(nameof(apiResourceName), apiResourceName);

        var request = new RestRequest("apiSecrets/apiResource/{apiResourceName}", Method.Put);
        request.AddUrlSegment("apiResourceName", apiResourceName);
        request.AddJsonBody(apiSecretDto);

        // ExecuteAsync, not ExecutePostAsync: the latter forces POST, which is the create endpoint (AB#8008).
        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<List<ApiResourceDto>> GetApiResources()
    {
        var request = new RestRequest("apiResources");
        var response = await Client.ExecuteAsync<List<ApiResourceDto>>(request);

        ValidateResponse(response);

        return response.Data ?? new List<ApiResourceDto>();
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateApiResource)]
    public async Task CreateApiResource(ApiResourceDto apiResourceDto)
    {
        var request = new RestRequest("apiResources", Method.Post);
        request.AddJsonBody(apiResourceDto);

        var response = await Client.ExecutePostAsync(request);

        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteApiResource)]
    public async Task DeleteApiResource(string name)
    {
        ArgumentValidation.ValidateString(nameof(name), name);

        var request = new RestRequest("apiResources/{name}", Method.Delete);
        request.AddUrlSegment("name", name);

        var response = await Client.ExecuteAsync(request);

        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateApiResource)]
    public async Task UpdateApiResource(string name, ApiResourceDto apiResourceDto)
    {
        ArgumentValidation.ValidateString(nameof(name), name);

        var request = new RestRequest("apiResources/{name}", Method.Put);
        request.AddUrlSegment("name", name);
        request.AddJsonBody(apiResourceDto);

        var response = await Client.ExecuteAsync(request);

        ValidateResponse(response);
    }
    
    /// <inheritdoc />
    public async Task<IEnumerable<EmailDomainGroupRuleDto>> GetEmailDomainGroupRules()
    {
        var request = new RestRequest("emailDomainGroupRules");

        var response = await Client.ExecuteAsync<EmailDomainGroupRulesResult>(request);
        ValidateResponse(response);

        return response.Data?.EmailDomainGroupRules ?? new List<EmailDomainGroupRuleDto>();
    }

    /// <inheritdoc />
    public async Task<EmailDomainGroupRuleDto> GetEmailDomainGroupRule(OctoObjectId rtId)
    {
        var request = new RestRequest("emailDomainGroupRules/{rtId}");
        request.AddUrlSegment("rtId", rtId);

        var response = await Client.ExecuteAsync<EmailDomainGroupRuleDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateEmailDomainGroupRule)]
    public async Task CreateEmailDomainGroupRule(EmailDomainGroupRuleDto rule)
    {
        var request = new RestRequest("emailDomainGroupRules", Method.Post);
        request.AddJsonBody(rule);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateEmailDomainGroupRule)]
    public async Task UpdateEmailDomainGroupRule(OctoObjectId rtId, EmailDomainGroupRuleDto rule)
    {
        var request = new RestRequest("emailDomainGroupRules/{rtId}", Method.Put);
        request.AddUrlSegment("rtId", rtId);
        request.AddJsonBody(rule);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteEmailDomainGroupRule)]
    public async Task DeleteEmailDomainGroupRule(OctoObjectId rtId)
    {
        var request = new RestRequest("emailDomainGroupRules/{rtId}", Method.Delete);
        request.AddUrlSegment("rtId", rtId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<GroupDto>> GetGroups()
    {
        var request = new RestRequest("groups");

        var response = await Client.ExecuteAsync<GroupsResult>(request);
        ValidateResponse(response);

        return response.Data?.Groups ?? new List<GroupDto>();
    }

    /// <inheritdoc />
    public async Task<GroupDto> GetGroup(OctoObjectId rtId)
    {
        var request = new RestRequest("groups/{rtId}");
        request.AddUrlSegment("rtId", rtId);

        var response = await Client.ExecuteAsync<GroupDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    public async Task<GroupDto> GetGroupByName(string name)
    {
        ArgumentValidation.ValidateString(nameof(name), name);

        var request = new RestRequest("groups/names/{name}");
        request.AddUrlSegment("name", name);

        var response = await Client.ExecuteAsync<GroupDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateGroup)]
    public async Task CreateGroup(CreateGroupDto group)
    {
        var request = new RestRequest("groups", Method.Post);
        request.AddJsonBody(group);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateGroup)]
    public async Task UpdateGroup(OctoObjectId rtId, UpdateGroupDto group)
    {
        var request = new RestRequest("groups/{rtId}", Method.Put);
        request.AddUrlSegment("rtId", rtId);
        request.AddJsonBody(group);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteGroup)]
    public async Task DeleteGroup(OctoObjectId rtId)
    {
        var request = new RestRequest("groups/{rtId}", Method.Delete);
        request.AddUrlSegment("rtId", rtId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateGroupRoles)]
    public async Task UpdateGroupRoles(OctoObjectId rtId, List<string> roleIds)
    {
        var request = new RestRequest("groups/{rtId}/roles", Method.Put);
        request.AddUrlSegment("rtId", rtId);
        request.AddJsonBody(roleIds);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.AddUserToGroup)]
    public async Task AddUserToGroup(OctoObjectId rtId, string userId)
    {
        ArgumentValidation.ValidateString(nameof(userId), userId);

        var request = new RestRequest("groups/{rtId}/members/users/{userId}", Method.Put);
        request.AddUrlSegment("rtId", rtId);
        request.AddUrlSegment("userId", userId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.RemoveUserFromGroup)]
    public async Task RemoveUserFromGroup(OctoObjectId rtId, string userId)
    {
        ArgumentValidation.ValidateString(nameof(userId), userId);

        var request = new RestRequest("groups/{rtId}/members/users/{userId}", Method.Delete);
        request.AddUrlSegment("rtId", rtId);
        request.AddUrlSegment("userId", userId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.AddClientToGroup)]
    public async Task AddClientToGroup(OctoObjectId rtId, string clientId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("groups/{rtId}/members/clients/{clientId}", Method.Put);
        request.AddUrlSegment("rtId", rtId);
        request.AddUrlSegment("clientId", clientId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.RemoveClientFromGroup)]
    public async Task RemoveClientFromGroup(OctoObjectId rtId, string clientId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("groups/{rtId}/members/clients/{clientId}", Method.Delete);
        request.AddUrlSegment("rtId", rtId);
        request.AddUrlSegment("clientId", clientId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.AddGroupToGroup)]
    public async Task AddGroupToGroup(OctoObjectId rtId, string childGroupId)
    {
        ArgumentValidation.ValidateString(nameof(childGroupId), childGroupId);

        var request = new RestRequest("groups/{rtId}/members/groups/{childGroupId}", Method.Put);
        request.AddUrlSegment("rtId", rtId);
        request.AddUrlSegment("childGroupId", childGroupId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.RemoveGroupFromGroup)]
    public async Task RemoveGroupFromGroup(OctoObjectId rtId, string childGroupId)
    {
        ArgumentValidation.ValidateString(nameof(childGroupId), childGroupId);

        var request = new RestRequest("groups/{rtId}/members/groups/{childGroupId}", Method.Delete);
        request.AddUrlSegment("rtId", rtId);
        request.AddUrlSegment("childGroupId", childGroupId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ExternalTenantUserMappingDto>> GetExternalTenantUserMappings(int? skip = null,
        int? take = null, string? sourceTenantId = null)
    {
        var request = new RestRequest("externalTenantUserMappings");

        if (skip.HasValue)
        {
            request.AddQueryParameter("skip", skip.Value);
        }

        if (take.HasValue)
        {
            request.AddQueryParameter("take", take.Value);
        }

        if (!string.IsNullOrWhiteSpace(sourceTenantId))
        {
            request.AddQueryParameter("sourceTenantId", sourceTenantId);
        }

        var response = await Client.ExecuteAsync<List<ExternalTenantUserMappingDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<ExternalTenantUserMappingDto>();
    }

    /// <inheritdoc />
    public async Task<ExternalTenantUserMappingDto> GetExternalTenantUserMapping(OctoObjectId rtId)
    {
        var request = new RestRequest("externalTenantUserMappings/{rtId}");
        request.AddUrlSegment("rtId", rtId);

        var response = await Client.ExecuteAsync<ExternalTenantUserMappingDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateExternalTenantUserMapping)]
    public async Task CreateExternalTenantUserMapping(CreateExternalTenantUserMappingDto mapping)
    {
        var request = new RestRequest("externalTenantUserMappings", Method.Post);
        request.AddJsonBody(mapping);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.GrantExternalTenantUser)]
    public async Task<ExternalTenantUserMappingDto> GrantExternalTenantUser(CreateExternalTenantUserMappingDto mapping)
    {
        ArgumentNullException.ThrowIfNull(mapping);

        var request = new RestRequest("externalTenantUserMappings", Method.Post);
        request.AddJsonBody(mapping);

        var response = await Client.ExecutePostAsync<ExternalTenantUserMappingDto>(request);
        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<CrossTenantGrantPermissionsDto> GetCrossTenantGrantPermissions()
    {
        var request = new RestRequest("crossTenantGrantPermissions");

        var response = await Client.ExecuteAsync<CrossTenantGrantPermissionsDto>(request);
        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<CrossTenantGrantPermissionsDto> UpdateCrossTenantGrantPermissions(
        CrossTenantGrantPermissionsDto permissions, string? ifMatch = null)
    {
        ArgumentNullException.ThrowIfNull(permissions);
        ArgumentNullException.ThrowIfNull(permissions.TargetTenantIds, nameof(permissions));

        var request = new RestRequest("crossTenantGrantPermissions", Method.Put);
        request.AddJsonBody(permissions);
        if (!string.IsNullOrWhiteSpace(ifMatch))
        {
            request.AddHeader("If-Match", ifMatch);
        }

        var response = await Client.ExecuteAsync<CrossTenantGrantPermissionsDto>(request);
        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<SourceUserLookupResultDto?> LookupSourceUser(SourceUserLookupRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.SourceTenantId))
        {
            throw new ArgumentException("The source tenant id is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.Identifier))
        {
            throw new ArgumentException("The exact user name or e-mail is required.", nameof(request));
        }

        var restRequest = new RestRequest("externalTenantUserMappings/sourceUserLookup", Method.Post);
        restRequest.AddJsonBody(request);

        var response = await Client.ExecutePostAsync<SourceUserLookupResultDto>(restRequest);
        if (response.StatusCode == HttpStatusCode.NotFound &&
            HasProblemCode(response.Content, CrossTenantGrantProblemCodes.SourceUserNotFound))
        {
            return null;
        }

        ValidateResponse(response);

        // null means "not found" to callers; a success without a user must not read as that answer.
        return response.Data ?? throw new ServiceClientResultException(
            "The source user lookup answered without a user.", response.StatusCode);
    }

    /// <summary>
    ///     True when <paramref name="content" /> is a problem answer whose <c>code</c> extension equals
    ///     <paramref name="code" />. A 404 without this code (e.g. a service without the route) is not taken for it.
    /// </summary>
    private static bool HasProblemCode(string? content, string code)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty("code", out var value) &&
                   value.ValueKind == JsonValueKind.String &&
                   value.GetString() == code;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UpdateExternalTenantUserMapping)]
    public async Task UpdateExternalTenantUserMapping(OctoObjectId rtId, UpdateExternalTenantUserMappingDto mapping)
    {
        var request = new RestRequest("externalTenantUserMappings/{rtId}", Method.Put);
        request.AddUrlSegment("rtId", rtId);
        request.AddJsonBody(mapping);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteExternalTenantUserMapping)]
    public async Task DeleteExternalTenantUserMapping(OctoObjectId rtId)
    {
        var request = new RestRequest("externalTenantUserMappings/{rtId}", Method.Delete);
        request.AddUrlSegment("rtId", rtId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ExternalTenantUserMappingDto>> GetAdminProvisioningMappings(string targetTenantId)
    {
        ArgumentValidation.ValidateString(nameof(targetTenantId), targetTenantId);

        var request = new RestRequest("adminProvisioning/{targetTenantId}");
        request.AddUrlSegment("targetTenantId", targetTenantId);

        var response = await Client.ExecuteAsync<List<ExternalTenantUserMappingDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<ExternalTenantUserMappingDto>();
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateAdminProvisioningMapping)]
    public async Task CreateAdminProvisioningMapping(string targetTenantId,
        CreateExternalTenantUserMappingDto mapping)
    {
        ArgumentValidation.ValidateString(nameof(targetTenantId), targetTenantId);

        var request = new RestRequest("adminProvisioning/{targetTenantId}", Method.Post);
        request.AddUrlSegment("targetTenantId", targetTenantId);
        request.AddJsonBody(mapping);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.ProvisionCurrentUser)]
    public async Task<ExternalTenantUserMappingDto?> ProvisionCurrentUser(string targetTenantId)
    {
        ArgumentValidation.ValidateString(nameof(targetTenantId), targetTenantId);

        var request = new RestRequest("adminProvisioning/{targetTenantId}/provisionCurrentUser", Method.Post);
        request.AddUrlSegment("targetTenantId", targetTenantId);

        var response = await Client.ExecutePostAsync<ExternalTenantUserMappingDto>(request);
        ValidateResponse(response);
        return response.Data;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteAdminProvisioningMapping)]
    public async Task DeleteAdminProvisioningMapping(string targetTenantId, OctoObjectId mappingRtId)
    {
        ArgumentValidation.ValidateString(nameof(targetTenantId), targetTenantId);

        var request = new RestRequest("adminProvisioning/{targetTenantId}/{mappingRtId}", Method.Delete);
        request.AddUrlSegment("targetTenantId", targetTenantId);
        request.AddUrlSegment("mappingRtId", mappingRtId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task ReconfigureLogLevelAsync(string loggerName, LogLevelDto minLogLevel, LogLevelDto maxLogLevel)
    {
        var request = new RestRequest("diagnostics/reconfigureLogLevel", Method.Post);
        request.AddQueryParameter("loggerName", loggerName);
        request.AddQueryParameter("minLogLevel", minLogLevel);
        request.AddQueryParameter("maxLogLevel", maxLogLevel);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ClientMirrorDto>> GetClientMirrors(string clientId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("clients/{id}/mirrors");
        request.AddUrlSegment("id", clientId);

        var response = await Client.ExecuteAsync<List<ClientMirrorDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<ClientMirrorDto>();
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.ProvisionClientInExistingTenants)]
    public async Task<ClientMirrorBackfillResponseDto> ProvisionClientInExistingTenants(string clientId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("clients/{id}/mirrors/provisionInExistingTenants", Method.Post);
        request.AddUrlSegment("id", clientId);

        var response = await Client.ExecuteAsync<ClientMirrorBackfillResponseDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.ProvisionClientInTenant)]
    public async Task<ClientMirrorProvisionResponseDto> ProvisionClientInTenant(string clientId, string childTenantId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("clients/{id}/mirrors/provisionInTenant", Method.Post);
        request.AddUrlSegment("id", clientId);
        request.AddQueryParameter("childTenantId", childTenantId);

        var response = await Client.ExecuteAsync<ClientMirrorProvisionResponseDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.UnprovisionClientFromTenant)]
    public async Task UnprovisionClientFromTenant(string clientId, string childTenantId)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("clients/{id}/mirrors/{childTenantId}", Method.Delete);
        request.AddUrlSegment("id", clientId);
        request.AddUrlSegment("childTenantId", childTenantId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.SetClientAutoProvisionInChildTenants)]
    public async Task SetClientAutoProvisionInChildTenants(string clientId, bool enabled)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);

        var request = new RestRequest("clients/{id}/autoProvisionInChildTenants", Method.Patch);
        request.AddUrlSegment("id", clientId);
        request.AddJsonBody(new SetAutoProvisionInChildTenantsDto(enabled));

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.ApplyClientOverlay)]
    public async Task<ApplyOverlayUrisResultDto> ApplyClientOverlay(string clientId, ApplyOverlayUrisDto dto)
    {
        ArgumentValidation.ValidateString(nameof(clientId), clientId);
        if (dto == null)
        {
            throw new ArgumentNullException(nameof(dto));
        }

        var request = new RestRequest("clients/{id}/overlayUris", Method.Post);
        request.AddUrlSegment("id", clientId);
        request.AddJsonBody(dto);

        var response = await Client.ExecuteAsync<ApplyOverlayUrisResultDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CleanOverlayEntries)]
    public async Task<CleanOverlayEntriesResultDto> CleanOverlayEntries(string? overlayName)
    {
        var request = new RestRequest("clients/cleanOverlayEntries", Method.Delete);
        if (!string.IsNullOrWhiteSpace(overlayName))
        {
            request.AddQueryParameter("overlayName", overlayName);
        }

        var response = await Client.ExecuteAsync<CleanOverlayEntriesResultDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    protected override Uri BuildServiceUri()
    {
        if (string.IsNullOrWhiteSpace(Options.EndpointUri))
        {
            throw new ServiceConfigurationMissingException("Identity services URI is missing.");
        }

        var identityOptions = (IdentityServiceClientOptions)Options;
        if (string.IsNullOrWhiteSpace(identityOptions.TenantId))
        {
            throw new ServiceConfigurationMissingException("Identity services tenant ID is missing.");
        }

        return new Uri(Options.EndpointUri).Append(identityOptions.TenantId!).Append("v1");
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DataPermissionDto>> GetDataPermissions()
    {
        var request = new RestRequest("dataPermissions");

        var response = await Client.ExecuteAsync<List<DataPermissionDto>>(request);
        ValidateResponse(response);

        return response.Data ?? new List<DataPermissionDto>();
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateDataPermission)]
    public async Task CreateDataPermission(DataPermissionDto dataPermission)
    {
        var request = new RestRequest("dataPermissions", Method.Post);
        request.AddJsonBody(dataPermission);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteDataPermission)]
    public async Task DeleteDataPermission(string permissionId)
    {
        var request = new RestRequest("dataPermissions/{permissionId}", Method.Delete);
        request.AddUrlSegment("permissionId", permissionId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.CreateDataPolicy)]
    public async Task<string> CreateDataPolicy(string permissionId, DataPolicyDto dataPolicy)
    {
        var request = new RestRequest("dataPermissions/{permissionId}/policies", Method.Post);
        request.AddUrlSegment("permissionId", permissionId);
        request.AddJsonBody(dataPolicy);

        var response = await Client.ExecutePostAsync<string>(request);
        ValidateResponse(response);

        return response.Data ?? string.Empty;
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.DeleteDataPolicy)]
    public async Task DeleteDataPolicy(string policyRtId)
    {
        var request = new RestRequest("dataPermissions/policies/{policyRtId}", Method.Delete);
        request.AddUrlSegment("policyRtId", policyRtId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.SetDataPolicyEnforcementMode)]
    public async Task SetDataPolicyEnforcementMode(string policyRtId, string enforcementMode)
    {
        var request = new RestRequest("dataPermissions/policies/{policyRtId}/enforcementMode", Method.Put);
        request.AddUrlSegment("policyRtId", policyRtId);
        request.AddJsonBody($"\"{enforcementMode}\"");

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.GrantDataPermissionToRole)]
    public async Task GrantDataPermissionToRole(string permissionId, string roleName)
    {
        var request = new RestRequest("dataPermissions/{permissionId}/roles/{roleName}", Method.Post);
        request.AddUrlSegment("permissionId", permissionId);
        request.AddUrlSegment("roleName", roleName);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    [Obsolete(IdentityMethodObsoleteMessages.RevokeDataPermissionFromRole)]
    public async Task RevokeDataPermissionFromRole(string permissionId, string roleName)
    {
        var request = new RestRequest("dataPermissions/{permissionId}/roles/{roleName}", Method.Delete);
        request.AddUrlSegment("permissionId", permissionId);
        request.AddUrlSegment("roleName", roleName);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <summary>
    ///     The body that names a secret: a handle of the identity service goes into <c>handle</c>, anything else (the
    ///     deprecated stored value or clear text) into <c>valueEncrypted</c>.
    /// </summary>
    private static ApiSecretReferenceDto SecretReference(string secretValue) =>
        secretValue.StartsWith(ApiSecretHandlePrefix, StringComparison.Ordinal)
            ? new ApiSecretReferenceDto { Handle = secretValue }
            : new ApiSecretReferenceDto { ValueEncrypted = secretValue };

    /// <summary>The prefix of the secret handles the identity service issues.</summary>
    internal const string ApiSecretHandlePrefix = "osh1.";
}
