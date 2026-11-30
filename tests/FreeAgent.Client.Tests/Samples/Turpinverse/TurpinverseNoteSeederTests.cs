#if NET10_0
using FreeAgent.Client.Samples.Shared.Turpinverse;

namespace FreeAgent.Client.Tests.Samples.Turpinverse;

public class TurpinverseNoteSeederTests
{
    [Fact]
    public void ResolveContactNoteOrganisationId_Note001_UsesTurpinEnterprises()
    {
        var organisationId = TurpinverseNoteSeeder.ResolveContactNoteOrganisationId(
            new TurpinverseCanonNote
            {
                NoteId = "note-001",
                Body = "Home books",
                DatedOn = "2026-03-01",
                ContactId = "dick-turpin"
            });

        Assert.Equal(TurpinverseNoteSeeder.Note001ContactOrganisationId, organisationId);
        Assert.Equal(TurpinverseContactCatalog.TurpinEnterprisesOrganisationId, organisationId);
    }
}

#endif
