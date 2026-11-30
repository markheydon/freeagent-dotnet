using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

internal static class TurpinverseOrganisationContactResolution
{
    public static async Task<long> ResolveContactIdAsync(
        FreeAgentClient client,
        TurpinverseContactCatalog contactCatalog,
        string organisationId,
        CancellationToken cancellationToken)
    {
        var organisation = contactCatalog.Organisations
            .FirstOrDefault(org => org.Id == organisationId)
            ?? throw new InvalidOperationException($"Turpinverse organisation '{organisationId}' was not found in canon.");

        var upsertEmail = TurpinverseContactMapper.ResolveUpsertEmail(organisation, contactCatalog.PersonasById);
        var contactsByEmail = await ContactSeederSupport.LoadExistingContactsByEmailAsync(client, cancellationToken);
        if (!contactsByEmail.TryGetValue(upsertEmail, out var contact))
        {
            throw new InvalidOperationException(
                $"No FreeAgent contact exists for organisation '{organisation.TradingName}'. Seed contacts first.");
        }

        return contact.ResourceId;
    }

    public static async Task<string> ResolveDefaultExpenseCategoryNominalCodeAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken)
    {
        var sets = await client.Categories.ListAsync(cancellationToken: cancellationToken);
        var category = sets.AdminExpensesCategories
            .FirstOrDefault(item => !string.IsNullOrWhiteSpace(item.NominalCode));

        if (category?.NominalCode is not { Length: > 0 } nominalCode)
        {
            throw new InvalidOperationException("No admin expenses category with a nominal code is available in FreeAgent.");
        }

        return nominalCode;
    }
}
