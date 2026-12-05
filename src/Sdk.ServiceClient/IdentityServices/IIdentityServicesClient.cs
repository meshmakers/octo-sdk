using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.ConstructionKit.Contracts;

namespace Meshmakers.Octo.Sdk.ServiceClient.IdentityServices;

/// <summary>
///     Interface for the identity services.
/// </summary>
public interface IIdentityServicesClient : IServiceClient
{
    /// <summary>
    ///     Returns the identity providers.
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<IdentityProviderDto>> GetIdentityProviders();

    /// <summary>
    ///     Gets an identity provider by id.
    /// </summary>
    /// <param name="rtId">The identifier of the identity provider</param>
    /// <returns></returns>
    Task<IdentityProviderDto> GetIdentityProvider(OctoObjectId rtId);

    /// <summary>
    ///     Creates an identity provider.
    /// </summary>
    /// <param name="identityProvider">The identity provider data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateIdentityProvider)]
    Task CreateIdentityProvider(IdentityProviderDto identityProvider);

    /// <summary>
    ///     Updates an identity provider.
    /// </summary>
    /// <param name="rtId">The identifier of the identity provider</param>
    /// <param name="identityProvider">The identity provider data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateIdentityProvider)]
    Task UpdateIdentityProvider(OctoObjectId rtId, IdentityProviderDto identityProvider);

    /// <summary>
    ///     Delete an identity provider.
    /// </summary>
    /// <param name="rtId">The identifier of the identity provider</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteIdentityProvider)]
    Task DeleteIdentityProvider(OctoObjectId rtId);

    /// <summary>
    ///     Gets a list of clients.
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<ClientDto>> GetClients();

    /// <summary>
    ///     Gets a client by id.
    /// </summary>
    /// <param name="clientId">The identifier of the client</param>
    /// <returns></returns>
    Task<ClientDto> GetClient(string clientId);

    /// <summary>
    ///     Creates a client.
    /// </summary>
    /// <param name="client">The client data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateClient)]
    Task CreateClient(ClientDto client);

    /// <summary>
    ///     Updates a client.
    /// </summary>
    /// <param name="clientId">The identifier of the client</param>
    /// <param name="client">The client data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateClient)]
    Task UpdateClient(string clientId, ClientDto client);

    /// <summary>
    ///     Deletes a client.
    /// </summary>
    /// <param name="clientId">The identifier of the client</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteClient)]
    Task DeleteClient(string clientId);

    /// <summary>
    ///     Gets a list of users.
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<UserDto>> GetUsers();

    /// <summary>
    ///     Gets a user by name or email.
    /// </summary>
    /// <param name="userNameOrEMailAddress">User name or e-mail of user</param>
    /// <returns></returns>
    Task<UserDto> GetUserByNameEmailOrId(string userNameOrEMailAddress);

    /// <summary>
    ///     Creates a user.
    /// </summary>
    /// <param name="userDto">User data transfer object</param>
    /// <returns></returns>
    /// <remarks>
    ///     The CK method <c>System.Identity/User.CreateUser-1</c> (<c>RtUserMethodClient.CreateUserAsync</c> generated from
    ///     <c>System.Identity-[3.2,4.0)</c>) replaces this REST method; obsolete since AB#8860. The REST method keeps
    ///     working during its REST window. See <c>docs/method-client-migration-guide.md</c>.
    /// </remarks>
    [Obsolete(UserMethodObsoleteMessages.CreateUser)]
    Task CreateUser(UserDto userDto);

    /// <summary>
    ///     Updates a user.
    /// </summary>
    /// <param name="userNameOrEMailAddress">User name or e-mail of user</param>
    /// <param name="userDto">User data transfer object</param>
    /// <returns></returns>
    Task UpdateUser(string userNameOrEMailAddress, UserDto userDto);

    /// <summary>
    ///     Deletes a user.
    /// </summary>
    /// <param name="userNameOrEMailAddress">User name or e-mail of user</param>
    /// <returns></returns>
    Task DeleteUser(string userNameOrEMailAddress);

    /// <summary>
    ///     Resets the password of a user. User name and new password travel in the request body
    ///     (<c>POST users/ResetPassword</c>); identity services since AB#8008 refuse the former query-parameter form,
    ///     older identity services do not accept the body form.
    /// </summary>
    /// <param name="userNameOrEMailAddress">User name or e-mail of user</param>
    /// <param name="password">New password</param>
    /// <returns></returns>
    /// <remarks>
    ///     The CK method <c>System.Identity/User.ResetPassword-1</c> (<c>RtUserMethodClient.ResetPasswordAsync</c> generated from
    ///     <c>System.Identity-[3.2,4.0)</c>) replaces this REST method; obsolete since AB#8860. The REST method keeps
    ///     working during its REST window. See <c>docs/method-client-migration-guide.md</c>.
    /// </remarks>
    [Obsolete(UserMethodObsoleteMessages.ResetPassword)]
    Task ResetPassword(string userNameOrEMailAddress, string password);

    /// <summary>
    ///     AB#7899: revokes all sessions and tokens of a user in the client's tenant — rotates the security stamp,
    ///     revokes refresh tokens and authorizations and removes the server-side browser sessions. Issued access tokens
    ///     stay valid until they expire.
    /// </summary>
    /// <param name="userName">User name</param>
    Task<UserSessionRevocationResultDto> RevokeUserSessions(string userName);

    /// <summary>
    ///     AB#7899: the same for every cross-tenant shadow user (<c>xt_*</c>) of the client's tenant.
    /// </summary>
    /// <param name="dryRun"><c>true</c>: count only, change nothing; <c>false</c>: revoke.</param>
    Task<ShadowUserSessionRevocationResultDto> RevokeShadowUserSessions(bool dryRun);
    
    /// <summary>
    ///     Gets a role by name.
    /// </summary>
    /// <param name="roleName">Name of role</param>
    /// <returns></returns>
    Task<RoleDto> GetRoleByName(string roleName);

    /// <summary>
    ///     Get a list of roles.
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<RoleDto>> GetRoles();

    /// <summary>
    ///     Creates a role
    /// </summary>
    /// <param name="roleDto">Role data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateRole)]
    Task CreateRole(RoleDto roleDto);

    /// <summary>
    ///     Updates a role.
    /// </summary>
    /// <param name="roleName">Name of role</param>
    /// <param name="roleDto">Role data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateRole)]
    Task UpdateRole(string roleName, RoleDto roleDto);

    /// <summary>
    ///     Deletes a role.
    /// </summary>
    /// <param name="roleName">Name of role</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteRole)]
    Task DeleteRole(string roleName);

    /// <summary>
    ///     Gets a list of scopes
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<ApiScopeDto>> GetApiScopes();

    /// <summary>
    ///     Gets an api scope by name.
    /// </summary>
    /// <param name="name">Name of scope</param>
    /// <returns></returns>
    Task<ApiScopeDto> GetApiScope(string name);

    /// <summary>
    ///     Deletes a scope.
    /// </summary>
    /// <param name="name">Name of scope</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteScope)]
    Task DeleteScope(string name);

    /// <summary>
    ///     Updates a scope
    /// </summary>
    /// <param name="name">Name of scope</param>
    /// <param name="scopeDto">Scope data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateApiScope)]
    Task UpdateApiScope(string name, ApiScopeDto scopeDto);

    /// <summary>
    ///     Creates a scope.
    /// </summary>
    /// <param name="apiScopeDto">Scope data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateApiScope)]
    Task CreateApiScope(ApiScopeDto apiScopeDto);

    /// <summary>
    ///     Deletes an api secret of a client (<c>POST apiSecrets/client/{clientId}/delete</c>, secret reference in the body).
    /// </summary>
    /// <param name="clientId">The client id of the secret</param>
    /// <param name="secretValue">
    ///     The handle of the secret (<see cref="ApiSecretDto.Handle" />, from the list of secrets); deprecated: the stored
    ///     value, or the clear text (only identity services that issue handles accept the clear text)
    /// </param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteApiSecretClient)]
    Task DeleteApiSecretClient(string clientId, string secretValue);

    /// <summary>
    ///     Deletes an api secret of a api resource (<c>POST apiSecrets/apiResource/{name}/delete</c>, secret reference in the
    ///     body).
    /// </summary>
    /// <param name="apiResourceName">The name of the API resource</param>
    /// <param name="secretValue">
    ///     The handle of the secret (<see cref="ApiSecretDto.Handle" />, from the list of secrets); deprecated: the stored
    ///     value, or the clear text (only identity services that issue handles accept the clear text)
    /// </param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteApiSecretApiResource)]
    Task DeleteApiSecretApiResource(string apiResourceName, string secretValue);

    /// <summary>
    ///     Gets the secrets of a client: metadata and a handle per secret (<see cref="ApiSecretDto.Handle" />), never the
    ///     stored value.
    /// </summary>
    /// <param name="clientId">The identifier of the client</param>
    /// <returns></returns>
    Task<IEnumerable<ApiSecretDto>> GetApiSecretsForClient(string clientId);

    /// <summary>
    ///     Gets a api secret for a client (<c>POST apiSecrets/client/{clientId}/lookup</c>, secret reference in the body).
    /// </summary>
    /// <param name="clientId">The identifier of the client</param>
    /// <param name="secretValue">
    ///     The handle of the secret (<see cref="ApiSecretDto.Handle" />, from the list of secrets); deprecated: the stored
    ///     value, or the clear text (only identity services that issue handles accept the clear text)
    /// </param>
    /// <returns></returns>
    Task<ApiSecretDto> GetApiSecretForClient(string clientId, string secretValue);

    /// <summary>
    ///     Gets the secrets of an API resource: metadata and a handle per secret (<see cref="ApiSecretDto.Handle" />), never
    ///     the stored value.
    /// </summary>
    /// <param name="apiResourceName">Name of API resource</param>
    /// <returns></returns>
    Task<IEnumerable<ApiSecretDto>> GetApiSecretsForApiResource(string apiResourceName);

    /// <summary>
    ///     Gets a api secret for a api resource (<c>POST apiSecrets/apiResource/{name}/lookup</c>, secret reference in the
    ///     body).
    /// </summary>
    /// <param name="apiResourceName">Name of API resource</param>
    /// <param name="secretValue">
    ///     The handle of the secret (<see cref="ApiSecretDto.Handle" />, from the list of secrets); deprecated: the stored
    ///     value, or the clear text (only identity services that issue handles accept the clear text)
    /// </param>
    /// <returns></returns>
    Task<ApiSecretDto> GetApiSecretForApiResource(string apiResourceName, string secretValue);

    /// <summary>
    ///     Creates an api secret for a client.
    /// </summary>
    /// <param name="clientId">The client id</param>
    /// <param name="apiSecretDto">The API secret data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateApiSecretForClient)]
    Task<ApiSecretDto> CreateApiSecretForClient(string clientId, ApiSecretDto apiSecretDto);

    /// <summary>
    ///     Creates an api secret for a api resource.
    /// </summary>
    /// <param name="apiResourceName">Name of API resource</param>
    /// <param name="apiSecretDto">The secret data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateApiSecretForApiResource)]
    Task<ApiSecretDto> CreateApiSecretForApiResource(string apiResourceName, ApiSecretDto apiSecretDto);

    /// <summary>
    ///     Updates an api secret of a client.
    /// </summary>
    /// <param name="clientId">The client id</param>
    /// <param name="apiSecretDto">The secret data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateApiSecretClient)]
    Task UpdateApiSecretClient(string clientId, ApiSecretDto apiSecretDto);

    /// <summary>
    ///     Updates an api secret of a api resource.
    /// </summary>
    /// <param name="apiResourceName">Name of API resource</param>
    /// <param name="apiSecretDto">API secret data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateApiSecretApiResource)]
    Task UpdateApiSecretApiResource(string apiResourceName, ApiSecretDto apiSecretDto);

    /// <summary>
    ///     Adds a role to a user.
    /// </summary>
    /// <param name="userNameOrEMailAddress">User name or E-Mail address of the user</param>
    /// <param name="roleId">The id of the role</param>
    /// <returns></returns>
    [Obsolete(UserMethodObsoleteMessages.AddRoleToUser)]
    Task AddRoleToUser(string userNameOrEMailAddress, string roleId);

    /// <summary>
    ///     Removes a role from a user.
    /// </summary>
    /// <param name="userNameOrEMailAddress">User name or E-Mail address of the user</param>
    /// <param name="roleId">The id of the role</param>
    /// <returns></returns>
    [Obsolete(UserMethodObsoleteMessages.RemoveRoleFromUser)]
    Task RemoveRoleFromUser(string userNameOrEMailAddress, string roleId);

    /// <summary>
    ///     Gets the role IDs directly assigned to a client (excluding group-inherited roles).
    /// </summary>
    /// <param name="clientId">The client id</param>
    /// <returns>The directly-assigned role IDs.</returns>
    Task<IEnumerable<string>> GetClientDirectRoles(string clientId);

    /// <summary>
    ///     Replaces the directly-assigned roles of a client with the given role IDs (replace-all).
    /// </summary>
    /// <param name="clientId">The client id</param>
    /// <param name="roleIds">The full target list of role IDs</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateClientRoles)]
    Task UpdateClientRoles(string clientId, List<string> roleIds);

    /// <summary>
    ///     Assigns a single role (by name) to a client.
    /// </summary>
    /// <param name="clientId">The client id</param>
    /// <param name="roleName">The role name</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.AddRoleToClient)]
    Task AddRoleToClient(string clientId, string roleName);

    /// <summary>
    ///     Removes a single role (by name) from a client.
    /// </summary>
    /// <param name="clientId">The client id</param>
    /// <param name="roleName">The role name</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.RemoveRoleFromClient)]
    Task RemoveRoleFromClient(string clientId, string roleName);

    /// <summary>
    ///     Gets a list of API resources.
    /// </summary>
    /// <returns></returns>
    Task<List<ApiResourceDto>> GetApiResources();

    /// <summary>
    ///     Creates an API resource.
    /// </summary>
    /// <param name="apiResourceDto">API resource data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateApiResource)]
    Task CreateApiResource(ApiResourceDto apiResourceDto);

    /// <summary>
    ///     Deletes an API resource.
    /// </summary>
    /// <param name="name">Name of API resource</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteApiResource)]
    Task DeleteApiResource(string name);

    /// <summary>
    ///     Updates an API resource.
    /// </summary>
    /// <param name="name">Name of API resource</param>
    /// <param name="apiResourceDto">API resource data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateApiResource)]
    Task UpdateApiResource(string name, ApiResourceDto apiResourceDto);
    
    /// <summary>
    ///     Gets all email domain group rules.
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<EmailDomainGroupRuleDto>> GetEmailDomainGroupRules();

    /// <summary>
    ///     Gets an email domain group rule by id.
    /// </summary>
    /// <param name="rtId">The identifier of the rule</param>
    /// <returns></returns>
    Task<EmailDomainGroupRuleDto> GetEmailDomainGroupRule(OctoObjectId rtId);

    /// <summary>
    ///     Creates an email domain group rule.
    /// </summary>
    /// <param name="rule">The rule data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateEmailDomainGroupRule)]
    Task CreateEmailDomainGroupRule(EmailDomainGroupRuleDto rule);

    /// <summary>
    ///     Updates an email domain group rule.
    /// </summary>
    /// <param name="rtId">The identifier of the rule</param>
    /// <param name="rule">The rule data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateEmailDomainGroupRule)]
    Task UpdateEmailDomainGroupRule(OctoObjectId rtId, EmailDomainGroupRuleDto rule);

    /// <summary>
    ///     Deletes an email domain group rule.
    /// </summary>
    /// <param name="rtId">The identifier of the rule</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteEmailDomainGroupRule)]
    Task DeleteEmailDomainGroupRule(OctoObjectId rtId);

    /// <summary>
    ///     Gets all groups.
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<GroupDto>> GetGroups();

    /// <summary>
    ///     Gets a group by id.
    /// </summary>
    /// <param name="rtId">The identifier of the group</param>
    /// <returns></returns>
    Task<GroupDto> GetGroup(OctoObjectId rtId);

    /// <summary>
    ///     Gets a group by name.
    /// </summary>
    /// <param name="name">The name of the group</param>
    /// <returns></returns>
    Task<GroupDto> GetGroupByName(string name);

    /// <summary>
    ///     Creates a group.
    /// </summary>
    /// <param name="group">The group data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateGroup)]
    Task CreateGroup(CreateGroupDto group);

    /// <summary>
    ///     Updates a group.
    /// </summary>
    /// <param name="rtId">The identifier of the group</param>
    /// <param name="group">The group data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateGroup)]
    Task UpdateGroup(OctoObjectId rtId, UpdateGroupDto group);

    /// <summary>
    ///     Deletes a group.
    /// </summary>
    /// <param name="rtId">The identifier of the group</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteGroup)]
    Task DeleteGroup(OctoObjectId rtId);

    /// <summary>
    ///     Updates the roles assigned to a group.
    /// </summary>
    /// <param name="rtId">The identifier of the group</param>
    /// <param name="roleIds">The list of role IDs to assign</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateGroupRoles)]
    Task UpdateGroupRoles(OctoObjectId rtId, List<string> roleIds);

    /// <summary>
    ///     Adds a user to a group.
    /// </summary>
    /// <param name="rtId">The identifier of the group</param>
    /// <param name="userId">The identifier of the user</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.AddUserToGroup)]
    Task AddUserToGroup(OctoObjectId rtId, string userId);

    /// <summary>
    ///     Removes a user from a group.
    /// </summary>
    /// <param name="rtId">The identifier of the group</param>
    /// <param name="userId">The identifier of the user</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.RemoveUserFromGroup)]
    Task RemoveUserFromGroup(OctoObjectId rtId, string userId);

    /// <summary>
    ///     Adds a client to a group.
    /// </summary>
    /// <param name="rtId">The identifier of the group</param>
    /// <param name="clientId">The identifier of the client</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.AddClientToGroup)]
    Task AddClientToGroup(OctoObjectId rtId, string clientId);

    /// <summary>
    ///     Removes a client from a group.
    /// </summary>
    /// <param name="rtId">The identifier of the group</param>
    /// <param name="clientId">The identifier of the client</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.RemoveClientFromGroup)]
    Task RemoveClientFromGroup(OctoObjectId rtId, string clientId);

    /// <summary>
    ///     Adds a child group to a parent group.
    /// </summary>
    /// <param name="rtId">The identifier of the parent group</param>
    /// <param name="childGroupId">The identifier of the child group</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.AddGroupToGroup)]
    Task AddGroupToGroup(OctoObjectId rtId, string childGroupId);

    /// <summary>
    ///     Removes a child group from a parent group.
    /// </summary>
    /// <param name="rtId">The identifier of the parent group</param>
    /// <param name="childGroupId">The identifier of the child group</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.RemoveGroupFromGroup)]
    Task RemoveGroupFromGroup(OctoObjectId rtId, string childGroupId);

    /// <summary>
    ///     Gets external tenant user mappings.
    /// </summary>
    /// <param name="skip">Number of items to skip</param>
    /// <param name="take">Number of items to take</param>
    /// <param name="sourceTenantId">Optional source tenant ID to filter by</param>
    /// <returns></returns>
    Task<IEnumerable<ExternalTenantUserMappingDto>> GetExternalTenantUserMappings(int? skip = null, int? take = null,
        string? sourceTenantId = null);

    /// <summary>
    ///     Gets an external tenant user mapping by id.
    /// </summary>
    /// <param name="rtId">The identifier of the mapping</param>
    /// <returns></returns>
    Task<ExternalTenantUserMappingDto> GetExternalTenantUserMapping(OctoObjectId rtId);

    /// <summary>
    ///     Creates an external tenant user mapping.
    /// </summary>
    /// <remarks>
    ///     <see cref="CreateExternalTenantUserMappingDto.GroupIds" /> (optional, AB#8340) makes the mapping a member of
    ///     target-tenant groups. A source tenant outside the registry ancestors of the client's tenant is accepted only
    ///     when it permits that tenant; otherwise the service answers <c>403</c>, code
    ///     <c>SourceTenantNotPermitted</c>. An unknown group answers <c>400</c>, code <c>UnknownGroup</c>; a second
    ///     mapping for the same source user <c>409</c>. These answers throw <see cref="ServiceClientResultException" />.
    /// </remarks>
    /// <param name="mapping">The mapping data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateExternalTenantUserMapping)]
    Task CreateExternalTenantUserMapping(CreateExternalTenantUserMappingDto mapping);

    /// <summary>
    ///     Creates an external tenant user mapping (a grant) and returns the mapping as stored (AB#8346).
    /// </summary>
    /// <remarks>
    ///     Same route and answers as <see cref="CreateExternalTenantUserMapping" />. The returned mapping carries what the
    ///     service actually stored: the user name read from the source tenant's user record (the request's
    ///     <see cref="CreateExternalTenantUserMappingDto.SourceUserName" /> is required but not used, AB#8343), the
    ///     registry spelling of the source tenant id and the names of the target-tenant groups the mapping became a member
    ///     of. Use <see cref="ServiceProblem.TryParse" /> on a thrown <see cref="ServiceClientResultException" /> to read
    ///     the problem code (<c>SourceTenantNotPermitted</c>, <c>UnknownGroup</c> with <c>unknownGroupIds</c>,
    ///     <c>ExternalTenantUserMappingAlreadyExists</c> with <c>existingMappingId</c>).
    /// </remarks>
    /// <param name="mapping">The mapping data transfer object</param>
    /// <returns>The stored mapping.</returns>
    [Obsolete(IdentityMethodObsoleteMessages.GrantExternalTenantUser)]
    Task<ExternalTenantUserMappingDto> GrantExternalTenantUser(CreateExternalTenantUserMappingDto mapping);

    /// <summary>
    ///     Reads the client tenant's allow-list as a source of sibling-tenant grants (<c>GET crossTenantGrantPermissions</c>,
    ///     AB#8345): the target tenants that may look up and grant this tenant's users.
    /// </summary>
    /// <remarks>
    ///     Only administrators of the client's tenant (roles <c>UserManagement</c> and <c>TenantManagement</c>, token issued
    ///     for that tenant) may read it; anyone else gets <c>403</c> (<see cref="ServiceClientResultException" />).
    /// </remarks>
    /// <returns>The allow-list; an empty list means nobody.</returns>
    Task<CrossTenantGrantPermissionsDto> GetCrossTenantGrantPermissions();

    /// <summary>
    ///     Replaces the client tenant's allow-list as a source of sibling-tenant grants (<c>PUT crossTenantGrantPermissions</c>,
    ///     AB#8345). <c>[]</c> withdraws every permission; lookups and new grants of a removed tenant stop at once,
    ///     existing grants are refused at their next token exchange.
    /// </summary>
    /// <remarks>
    ///     Only administrators of the client's tenant may change it (<c>403</c> otherwise). An invalid entry (format, more
    ///     than 200 entries, the tenant itself) answers <c>400</c> and nothing is changed. Both throw
    ///     <see cref="ServiceClientResultException" />.
    /// </remarks>
    /// <param name="permissions">The complete new list.</param>
    /// <param name="ifMatch">
    ///     Optional entity tag of the list as read before, sent as <c>If-Match</c> header for optimistic concurrency.
    ///     Reserved for AB#8432: identity services before it ignore the header, so a concurrent change is not detected yet.
    ///     <c>null</c> sends no header.
    /// </param>
    /// <returns>The list as stored (normalized by the service).</returns>
    Task<CrossTenantGrantPermissionsDto> UpdateCrossTenantGrantPermissions(CrossTenantGrantPermissionsDto permissions,
        string? ifMatch = null);

    /// <summary>
    ///     Looks up exactly one user of a source tenant by exact user name or exact e-mail, in the client's tenant as
    ///     target tenant (<c>POST ExternalTenantUserMappings/sourceUserLookup</c>, AB#8340). Use the result to create the
    ///     mapping with <see cref="CreateExternalTenantUserMapping" />.
    /// </summary>
    /// <remarks>
    ///     The service answers every negative case with the same <c>404</c> (code <c>SourceUserNotFound</c>): user or
    ///     tenant absent, source tenant does not permit the target tenant, shadow user, locked user, several matches.
    ///     This method returns <c>null</c> for that answer. A rate-limited call (<c>429</c>), missing rights (<c>403</c>)
    ///     and every other failure throw <see cref="ServiceClientResultException" />.
    /// </remarks>
    /// <param name="request">Source tenant id and the exact user name or e-mail</param>
    /// <returns>The user found, or <c>null</c> when the service answered <c>SourceUserNotFound</c>.</returns>
    Task<SourceUserLookupResultDto?> LookupSourceUser(SourceUserLookupRequestDto request);

    /// <summary>
    ///     Updates an external tenant user mapping.
    /// </summary>
    /// <param name="rtId">The identifier of the mapping</param>
    /// <param name="mapping">The mapping data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.UpdateExternalTenantUserMapping)]
    Task UpdateExternalTenantUserMapping(OctoObjectId rtId, UpdateExternalTenantUserMappingDto mapping);

    /// <summary>
    ///     Deletes an external tenant user mapping.
    /// </summary>
    /// <param name="rtId">The identifier of the mapping</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteExternalTenantUserMapping)]
    Task DeleteExternalTenantUserMapping(OctoObjectId rtId);

    /// <summary>
    ///     Gets admin provisioning mappings for a target tenant.
    /// </summary>
    /// <param name="targetTenantId">The target tenant ID</param>
    /// <returns></returns>
    Task<IEnumerable<ExternalTenantUserMappingDto>> GetAdminProvisioningMappings(string targetTenantId);

    /// <summary>
    ///     Creates an admin provisioning mapping in a target tenant.
    /// </summary>
    /// <param name="targetTenantId">The target tenant ID</param>
    /// <param name="mapping">The mapping data transfer object</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.CreateAdminProvisioningMapping)]
    Task CreateAdminProvisioningMapping(string targetTenantId, CreateExternalTenantUserMappingDto mapping);

    /// <summary>
    ///     Provisions the current user in a target tenant.
    /// </summary>
    /// <remarks>
    ///     When the calling token belongs to a cross-tenant shadow user (a session scoped to an intermediate
    ///     tenant), the identity service writes the mapping for the home identity of that user (AB#8017); the
    ///     returned mapping names the source tenant and user it was written for.
    /// </remarks>
    /// <param name="targetTenantId">The target tenant ID</param>
    /// <returns>The mapping that provisions the user in the target tenant, or null when the service sent no body.</returns>
    [Obsolete(IdentityMethodObsoleteMessages.ProvisionCurrentUser)]
    Task<ExternalTenantUserMappingDto?> ProvisionCurrentUser(string targetTenantId);

    /// <summary>
    ///     Deletes an admin provisioning mapping from a target tenant.
    /// </summary>
    /// <param name="targetTenantId">The target tenant ID</param>
    /// <param name="mappingRtId">The identifier of the mapping</param>
    /// <returns></returns>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteAdminProvisioningMapping)]
    Task DeleteAdminProvisioningMapping(string targetTenantId, OctoObjectId mappingRtId);

    /// <summary>
    ///     Reconfigure the log level of the service.
    /// </summary>
    /// <param name="loggerName">Logger pattern name, e. g. Microsoft.*</param>
    /// <param name="minLogLevel">Minimal log level to be logged.</param>
    /// <param name="maxLogLevel">Maximum log level to be logged.</param>
    /// <returns></returns>
    Task ReconfigureLogLevelAsync(string loggerName, LogLevelDto minLogLevel, LogLevelDto maxLogLevel);

    /// <summary>
    ///     Lists the child tenants a ClientCredentials client has been
    ///     auto-provisioned into.
    /// </summary>
    Task<IEnumerable<ClientMirrorDto>> GetClientMirrors(string clientId);

    /// <summary>
    ///     Backfill: provisions this client into every existing child tenant of the
    ///     caller. Server returns <c>400</c> if the client isn't flagged with
    ///     <see cref="ClientDto.AutoProvisionInChildTenants"/>=true.
    /// </summary>
    [Obsolete(IdentityMethodObsoleteMessages.ProvisionClientInExistingTenants)]
    Task<ClientMirrorBackfillResponseDto> ProvisionClientInExistingTenants(string clientId);

    /// <summary>
    ///     Provisions this client into a single named child tenant.
    /// </summary>
    [Obsolete(IdentityMethodObsoleteMessages.ProvisionClientInTenant)]
    Task<ClientMirrorProvisionResponseDto> ProvisionClientInTenant(string clientId, string childTenantId);

    /// <summary>
    ///     Removes a single mirror (drops both the child-side <c>RtClient</c> and
    ///     the parent's tracking row).
    /// </summary>
    [Obsolete(IdentityMethodObsoleteMessages.UnprovisionClientFromTenant)]
    Task UnprovisionClientFromTenant(string clientId, string childTenantId);

    /// <summary>
    ///     Flips the <see cref="ClientDto.AutoProvisionInChildTenants"/> flag on a
    ///     client without rewriting the full client object.
    /// </summary>
    [Obsolete(IdentityMethodObsoleteMessages.SetClientAutoProvisionInChildTenants)]
    Task SetClientAutoProvisionInChildTenants(string clientId, bool enabled);

    /// <summary>
    ///     Applies an overlay URI set to a client (AB#4209 Step 4). The endpoint dedupes
    ///     each incoming URI against the existing list contents and appends new entries
    ///     with <c>Source = "overlay:&lt;OverlayName&gt;"</c>. Idempotent — re-running with
    ///     the same payload is a no-op (no DB write, no cache invalidation). Returns
    ///     per-list <c>(Added, SkippedDuplicate)</c> counts.
    /// </summary>
    [Obsolete(IdentityMethodObsoleteMessages.ApplyClientOverlay)]
    Task<ApplyOverlayUrisResultDto> ApplyClientOverlay(string clientId, ApplyOverlayUrisDto dto);

    /// <summary>
    ///     Strips overlay URI entries from every blueprint-managed client in the tenant
    ///     (AB#4209 Step 5). Without <paramref name="overlayName"/>: strips every entry
    ///     where <c>Source</c> starts with <c>overlay:</c>. With <paramref name="overlayName"/>:
    ///     strips only entries where <c>Source</c> matches <c>overlay:&lt;overlayName&gt;</c>
    ///     exactly. Idempotent — clients with nothing to remove skip the per-client
    ///     <c>UpdateAsync</c> + cache invalidation. Returns per-client and total counts.
    /// </summary>
    [Obsolete(IdentityMethodObsoleteMessages.CleanOverlayEntries)]
    Task<CleanOverlayEntriesResultDto> CleanOverlayEntries(string? overlayName);

    /// <summary>
    ///     Returns all data permissions with their policies and role grants (AB#4972).
    /// </summary>
    Task<IEnumerable<DataPermissionDto>> GetDataPermissions();

    /// <summary>
    ///     Creates a data permission.
    /// </summary>
    /// <param name="dataPermission">The permission to create</param>
    [Obsolete(IdentityMethodObsoleteMessages.CreateDataPermission)]
    Task CreateDataPermission(DataPermissionDto dataPermission);

    /// <summary>
    ///     Removes a data permission including its policies.
    /// </summary>
    /// <param name="permissionId">Dot-namespaced permission id</param>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteDataPermission)]
    Task DeleteDataPermission(string permissionId);

    /// <summary>
    ///     Creates a policy bound to a data permission. Returns the policy rtId.
    /// </summary>
    /// <param name="permissionId">Dot-namespaced permission id</param>
    /// <param name="dataPolicy">The policy to create</param>
    [Obsolete(IdentityMethodObsoleteMessages.CreateDataPolicy)]
    Task<string> CreateDataPolicy(string permissionId, DataPolicyDto dataPolicy);

    /// <summary>
    ///     Removes a policy.
    /// </summary>
    /// <param name="policyRtId">RtId of the policy</param>
    [Obsolete(IdentityMethodObsoleteMessages.DeleteDataPolicy)]
    Task DeleteDataPolicy(string policyRtId);

    /// <summary>
    ///     Switches a policy between Enforce and AuditOnly.
    /// </summary>
    /// <param name="policyRtId">RtId of the policy</param>
    /// <param name="enforcementMode">"Enforce" or "AuditOnly"</param>
    [Obsolete(IdentityMethodObsoleteMessages.SetDataPolicyEnforcementMode)]
    Task SetDataPolicyEnforcementMode(string policyRtId, string enforcementMode);

    /// <summary>
    ///     Grants a data permission to a role.
    /// </summary>
    /// <param name="permissionId">Dot-namespaced permission id</param>
    /// <param name="roleName">Name of the role</param>
    [Obsolete(IdentityMethodObsoleteMessages.GrantDataPermissionToRole)]
    Task GrantDataPermissionToRole(string permissionId, string roleName);

    /// <summary>
    ///     Revokes a data permission from a role.
    /// </summary>
    /// <param name="permissionId">Dot-namespaced permission id</param>
    /// <param name="roleName">Name of the role</param>
    [Obsolete(IdentityMethodObsoleteMessages.RevokeDataPermissionFromRole)]
    Task RevokeDataPermissionFromRole(string permissionId, string roleName);
}
