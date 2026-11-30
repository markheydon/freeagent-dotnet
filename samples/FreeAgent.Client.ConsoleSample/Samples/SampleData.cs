namespace FreeAgent.Client.ConsoleSample.Samples;

/// <summary>
/// Resolves sandbox entities for examples without prompting the user.
/// </summary>
internal sealed class SampleData
{
    private readonly SampleContext _context;

    /// <summary>
    /// Initialises sample data helpers.
    /// </summary>
    /// <param name="context">Shared sample context.</param>
    public SampleData(SampleContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Returns the first bank account from the bank accounts list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A bank account.</returns>
    public async Task<BankAccount> GetFirstBankAccountAsync(CancellationToken cancellationToken = default)
    {
        var bankAccounts = await _context.Client.BankAccounts.ListAsync(cancellationToken: cancellationToken);
        if (bankAccounts.Count == 0)
        {
            SampleContext.Skip("no bank accounts found in sandbox account");
        }

        return bankAccounts[0];
    }

    /// <summary>
    /// Returns the first bank transaction explanation for the first bank account.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A bank transaction explanation.</returns>
    public async Task<BankTransactionExplanation> GetFirstBankTransactionExplanationAsync(CancellationToken cancellationToken = default)
    {
        var bankAccount = await GetFirstBankAccountAsync(cancellationToken);
        var explanations = await _context.Client.BankTransactionExplanations.ListAsync(
            bankAccountId: bankAccount.ResourceId,
            cancellationToken: cancellationToken);

        if (explanations.Count == 0)
        {
            SampleContext.Skip("no bank transaction explanations found for the first bank account");
        }

        return explanations[0];
    }

    /// <summary>
    /// Returns the first contact from the active contacts list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A contact.</returns>
    public async Task<Contact> GetFirstContactAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.Contacts.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no contacts found in sandbox account");
        }

        return page.Items[0];
    }

    /// <summary>
    /// Returns the first project from the projects list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A project.</returns>
    public async Task<Project> GetFirstProjectAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.Projects.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no projects found in sandbox account");
        }

        return page.Items[0];
    }

    /// <summary>
    /// Returns a project picked from the first page of results.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A project.</returns>
    public async Task<Project> GetRandomProjectAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.Projects.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no projects found in sandbox account");
        }

        var index = Random.Shared.Next(page.Items.Count);
        return page.Items[index];
    }

    /// <summary>
    /// Returns the first task from the tasks list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    public async Task<ProjectTask> GetFirstTaskAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.ProjectTasks.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no tasks found in sandbox account");
        }

        return page.Items[0];
    }

    /// <summary>
    /// Returns the first timeslip from the timeslips list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A timeslip.</returns>
    public async Task<Timeslip> GetFirstTimeslipAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.Timeslips.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no timeslips found in sandbox account");
        }

        return page.Items[0];
    }

    /// <summary>
    /// Returns the first note from a contact or project in the sandbox account.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A note.</returns>
    public async Task<Note> GetFirstNoteAsync(CancellationToken cancellationToken = default)
    {
        var contact = await GetFirstContactAsync(cancellationToken);
        var contactNotes = await _context.Client.Notes.ListContactNotesAsync(
            contactId: contact.ResourceId,
            cancellationToken: cancellationToken);
        if (contactNotes.Count > 0)
        {
            return contactNotes[0];
        }

        var project = await GetFirstProjectAsync(cancellationToken);
        var projectNotes = await _context.Client.Notes.ListProjectNotesAsync(
            projectId: project.ResourceId,
            cancellationToken: cancellationToken);
        if (projectNotes.Count > 0)
        {
            return projectNotes[0];
        }

        SampleContext.Skip("no notes found in sandbox account");
        return default!;
    }

    /// <summary>
    /// Returns the nominal code of the first income category.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An income category nominal code.</returns>
    public async Task<string> GetFirstIncomeCategoryNominalCodeAsync(CancellationToken cancellationToken = default)
    {
        var sets = await _context.Client.Categories.ListAsync(cancellationToken: cancellationToken);
        if (sets.IncomeCategories.Count == 0)
        {
            SampleContext.Skip("no income categories found in sandbox account");
        }

        var nominalCode = sets.IncomeCategories[0].NominalCode;
        if (string.IsNullOrWhiteSpace(nominalCode))
        {
            SampleContext.Skip("first income category has no nominal code");
        }

        return nominalCode;
    }

    /// <summary>
    /// Returns the first invoice from the invoices list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An invoice.</returns>
    public async Task<Invoice> GetFirstInvoiceAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.Invoices.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no invoices found in sandbox account");
        }

        return page.Items[0];
    }

    /// <summary>
    /// Returns an invoice that can receive a bank receipt (not draft or already paid).
    /// </summary>
    public async Task<Invoice> GetFirstReceiptableInvoiceAsync(CancellationToken cancellationToken = default)
    {
        await foreach (var invoice in _context.Client.Invoices.ListAutoPagingAsync(
                           perPage: 100,
                           cancellationToken: cancellationToken))
        {
            if (IsReceiptableInvoice(invoice))
            {
                return invoice;
            }
        }

        SampleContext.Skip(
            "no open or overdue invoice available for invoice receipt probe (draft and paid invoices cannot be used)");
        return null!;
    }

    private static bool IsReceiptableInvoice(Invoice invoice) =>
        invoice.Status is InvoiceStatus.Open
            or InvoiceStatus.Overdue
            or InvoiceStatus.ScheduledToEmail
            or InvoiceStatus.ZeroValue;

    /// <summary>
    /// Returns the first estimate from the estimates list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An estimate.</returns>
    public async Task<Estimate> GetFirstEstimateAsync(CancellationToken cancellationToken = default)
    {
        const string turpinverseReferencePrefix = "turpinverse:";
        Estimate? fallback = null;

        await foreach (var estimate in _context.Client.Estimates.ListAutoPagingAsync(
                           perPage: 50,
                           cancellationToken: cancellationToken))
        {
            fallback ??= estimate;

            if (estimate.Reference?.StartsWith(turpinverseReferencePrefix, StringComparison.Ordinal) == true)
            {
                return estimate;
            }
        }

        if (fallback is null)
        {
            SampleContext.Skip("no estimates found in sandbox account");
        }

        return fallback;
    }

    /// <summary>
    /// Returns the first credit note from the credit notes list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A credit note.</returns>
    public async Task<CreditNote> GetFirstCreditNoteAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.CreditNotes.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no credit notes found in sandbox account");
        }

        return page.Items[0];
    }

    /// <summary>
    /// Returns the first bill from the bills list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A bill.</returns>
    public async Task<Bill> GetFirstBillAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.Bills.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no bills found in sandbox account");
        }

        return page.Items[0];
    }

    /// <summary>
    /// Returns the first expense from a list call.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An expense.</returns>
    public async Task<Expense> GetFirstExpenseAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.Expenses.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no expenses found in sandbox account");
        }

        return page.Items[0];
    }

    /// <summary>
    /// Returns the identifier of the first attachment found on an expense in the sandbox account.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An attachment identifier.</returns>
    public async Task<long> GetFirstAttachmentIdAsync(CancellationToken cancellationToken = default)
    {
        const int maxExpensesToScan = 500;
        var scanned = 0;
        await foreach (var expense in _context.Client.Expenses.ListAutoPagingAsync(
                           perPage: 100,
                           cancellationToken: cancellationToken))
        {
            if (scanned++ >= maxExpensesToScan)
            {
                break;
            }

            var detail = await _context.Client.Expenses.GetExpenseAsync(
                expense.ResourceId,
                cancellationToken: cancellationToken);

            if (detail.Attachment?.Url is null)
            {
                continue;
            }

            try
            {
                return AttachmentReference.Parse(detail.Attachment.Url).Id;
            }
            catch (ArgumentException)
            {
                continue;
            }
        }

        SampleContext.Skip($"no expenses with attachments found in the first {maxExpensesToScan} expenses");
        return 0;
    }

    /// <summary>
    /// Returns the nominal code of the first admin expenses category.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An admin expenses category nominal code.</returns>
    public async Task<string> GetFirstAdminExpensesCategoryNominalCodeAsync(CancellationToken cancellationToken = default)
    {
        var sets = await _context.Client.Categories.ListAsync(cancellationToken: cancellationToken);
        if (sets.AdminExpensesCategories.Count == 0)
        {
            SampleContext.Skip("no admin expenses categories found in sandbox account");
        }

        var nominalCode = sets.AdminExpensesCategories[0].NominalCode;
        if (string.IsNullOrWhiteSpace(nominalCode))
        {
            SampleContext.Skip("first admin expenses category has no nominal code");
        }

        return nominalCode;
    }

    /// <summary>
    /// Returns the first credit note reconciliation from the reconciliations list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A credit note reconciliation.</returns>
    public async Task<CreditNoteReconciliation> GetFirstCreditNoteReconciliationAsync(CancellationToken cancellationToken = default)
    {
        var reconciliations = await _context.Client.CreditNoteReconciliations.ListAsync(cancellationToken: cancellationToken);
        if (reconciliations.Count == 0)
        {
            SampleContext.Skip("no credit note reconciliations found in sandbox account");
        }

        return reconciliations[0];
    }

    /// <summary>
    /// Returns the first recurring invoice from the recurring invoices list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A recurring invoice.</returns>
    public async Task<RecurringInvoice> GetFirstRecurringInvoiceAsync(CancellationToken cancellationToken = default)
    {
        var page = await _context.Client.RecurringInvoices.ListAsync(perPage: 25, cancellationToken: cancellationToken);
        if (page.Items.Count == 0)
        {
            SampleContext.Skip("no recurring invoices found in sandbox account");
        }

        return page.Items[0];
    }

    /// <summary>
    /// Returns the first user from the users list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A user.</returns>
    public async Task<User> GetFirstUserAsync(CancellationToken cancellationToken = default)
    {
        var users = await _context.Client.Users.ListAsync(cancellationToken: cancellationToken);
        if (users.Count == 0)
        {
            SampleContext.Skip("no users found in sandbox account");
        }

        return users[0];
    }

    /// <summary>
    /// Returns the first stock item from the stock items list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A stock item.</returns>
    public async Task<StockItem> GetFirstStockItemAsync(CancellationToken cancellationToken = default)
    {
        var stockItems = await _context.Client.StockItems.ListAsync(cancellationToken: cancellationToken);
        if (stockItems.Count == 0)
        {
            SampleContext.Skip("no stock items found in sandbox account");
        }

        return stockItems[0];
    }

    /// <summary>
    /// Returns the first hire purchase from the hire purchases list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A hire purchase.</returns>
    public async Task<HirePurchase> GetFirstHirePurchaseAsync(CancellationToken cancellationToken = default)
    {
        var hirePurchases = await _context.Client.HirePurchases.ListAsync(cancellationToken: cancellationToken);
        if (hirePurchases.Count == 0)
        {
            SampleContext.Skip("no hire purchases found in sandbox account (UK hire purchase bills only)");
        }

        return hirePurchases[0];
    }

    /// <summary>
    /// Returns the first price list item from the price list items list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A price list item.</returns>
    public async Task<PriceListItem> GetFirstPriceListItemAsync(CancellationToken cancellationToken = default)
    {
        var items = await _context.Client.PriceListItems.ListAsync(cancellationToken: cancellationToken);
        if (items.Count == 0)
        {
            SampleContext.Skip("no price list items found in sandbox account");
        }

        return items[0];
    }
}
