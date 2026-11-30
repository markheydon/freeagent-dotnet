using System.Globalization;
using System.Net;
using System.Net.Http;
using FreeAgent.Client;
using FreeAgent.Client.Infrastructure.Http;
using FreeAgent.Client.Services.BankTransactions;
using FreeAgent.Client.Tests.TestSupport;

namespace FreeAgent.Client.Tests.Services.BankTransactions;

public class CompanyBankActivityLoadTests
{
    [Fact]
    public async Task LoadCompanyBankActivityAsync_AllAccounts_FansOutTransactionsAndExplanationList()
    {
        var service = CreateService(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/v2/bank_accounts")
            {
                return Ok("""
                    {
                      "bank_accounts": [
                        { "url": "https://api.freeagent.com/v2/bank_accounts/1", "name": "Current" }
                      ]
                    }
                    """);
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transactions")
            {
                Assert.Contains("bank_account=", request.RequestUri.Query, StringComparison.Ordinal);
                return Ok("""
                    {
                      "bank_transactions": [
                        {
                          "url": "https://api.freeagent.com/v2/bank_transactions/8",
                          "bank_account": "https://api.freeagent.com/v2/bank_accounts/1",
                          "dated_on": "2020-07-06",
                          "unexplained_amount": "0.0",
                          "bank_transaction_explanations": []
                        }
                      ]
                    }
                    """);
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transaction_explanations")
            {
                return Ok("""
                    {
                      "bank_transaction_explanations": [
                        {
                          "url": "https://api.freeagent.com/v2/bank_transaction_explanations/20",
                          "bank_transaction": "https://api.freeagent.com/v2/bank_transactions/8",
                          "bank_account": "https://api.freeagent.com/v2/bank_accounts/1",
                          "type": "Payment",
                          "entry_type": "Accommodation",
                          "gross_value": "-100.0",
                          "category": "https://api.freeagent.com/v2/categories/601"
                        }
                      ]
                    }
                    """);
            }

            throw new InvalidOperationException($"Unexpected request: {request.RequestUri}");
        });
        var activity = await service.LoadCompanyBankActivityAsync();

        Assert.Single(activity.BankAccounts);
        Assert.Single(activity.BankTransactions);
        Assert.Single(activity.BankTransactionExplanations);
        Assert.Equal(8, activity.BankTransactionExplanations[0].BankTransactionId);
    }

    [Fact]
    public async Task LoadCompanyBankActivityAsync_ExplicitAccountId_UsesGetBankAccount()
    {
        var sawAccountList = false;
        var service = CreateService(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/v2/bank_accounts")
            {
                sawAccountList = true;
                throw new InvalidOperationException("Account list should not be called when explicit ids are supplied.");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_accounts/2")
            {
                return Ok("""{ "bank_account": { "url": "https://api.freeagent.com/v2/bank_accounts/2", "name": "Savings" } }""");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transactions")
            {
                return Ok("""{ "bank_transactions": [] }""");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transaction_explanations")
            {
                return Ok("""{ "bank_transaction_explanations": [] }""");
            }

            throw new InvalidOperationException($"Unexpected request: {request.RequestUri}");
        });

        var activity = await service.LoadCompanyBankActivityAsync(new CompanyBankActivityLoadOptions
        {
            BankAccountIds = [2],
        });

        Assert.False(sawAccountList);
        Assert.Single(activity.BankAccounts);
        Assert.Equal(2, activity.BankAccounts[0].ResourceId);
    }

    [Fact]
    public async Task LoadCompanyBankActivityAsync_UnknownAccountId_Throws()
    {
        var service = CreateService(
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
            maxRequests: 1);

        await Assert.ThrowsAnyAsync<Exception>(() => service.LoadCompanyBankActivityAsync(new CompanyBankActivityLoadOptions
        {
            BankAccountIds = [404],
            Sections = CompanyBankActivitySections.Transactions,
        }));
    }

    [Fact]
    public async Task LoadCompanyBankActivityAsync_FollowsTransactionPaging()
    {
        var transactionCalls = 0;
        var service = CreateService(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/v2/bank_accounts")
            {
                return Ok("""{ "bank_accounts": [ { "url": "https://api.freeagent.com/v2/bank_accounts/1" } ] }""");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transactions")
            {
                transactionCalls++;
                if (transactionCalls == 1)
                {
                    Assert.Contains("page=1", request.RequestUri.Query, StringComparison.Ordinal);
                    Assert.Contains("per_page=100", request.RequestUri.Query, StringComparison.Ordinal);
                    var response = Ok("""
                        {
                          "bank_transactions": [
                            { "url": "https://api.freeagent.com/v2/bank_transactions/1" }
                          ]
                        }
                        """);
                    response.Headers.TryAddWithoutValidation("X-Total-Count", "150");
                    return response;
                }

                Assert.Contains("page=2", request.RequestUri.Query, StringComparison.Ordinal);
                return Ok("""{ "bank_transactions": [ { "url": "https://api.freeagent.com/v2/bank_transactions/2" } ] }""");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transaction_explanations")
            {
                return Ok("""{ "bank_transaction_explanations": [] }""");
            }

            throw new InvalidOperationException($"Unexpected request: {request.RequestUri}");
        });

        var activity = await service.LoadCompanyBankActivityAsync(new CompanyBankActivityLoadOptions
        {
            Sections = CompanyBankActivitySections.Transactions | CompanyBankActivitySections.Explanations,
        });

        Assert.Equal(2, transactionCalls);
        Assert.Equal(2, activity.BankTransactions.Count);
    }

    [Fact]
    public async Task LoadCompanyBankActivityAsync_WithoutExplanationsSection_SkipsExplanationList()
    {
        var sawExplanations = false;
        var service = CreateService(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/v2/bank_accounts")
            {
                return Ok("""{ "bank_accounts": [ { "url": "https://api.freeagent.com/v2/bank_accounts/1" } ] }""");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transactions")
            {
                return Ok("""{ "bank_transactions": [ { "url": "https://api.freeagent.com/v2/bank_transactions/1" } ] }""");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transaction_explanations")
            {
                sawExplanations = true;
            }

            throw new InvalidOperationException($"Unexpected request: {request.RequestUri}");
        });

        var activity = await service.LoadCompanyBankActivityAsync(new CompanyBankActivityLoadOptions
        {
            Sections = CompanyBankActivitySections.Transactions,
        });

        Assert.False(sawExplanations);
        Assert.Empty(activity.BankTransactionExplanations);
        Assert.Single(activity.BankTransactions);
    }

    [Fact]
    public async Task LoadCompanyBankActivityAsync_WithView_FiltersExplanationsToLoadedTransactions()
    {
        var service = CreateService(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/v2/bank_accounts")
            {
                return Ok("""{ "bank_accounts": [ { "url": "https://api.freeagent.com/v2/bank_accounts/1" } ] }""");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transactions")
            {
                Assert.Contains("view=unexplained", request.RequestUri.Query, StringComparison.Ordinal);
                return Ok("""
                    {
                      "bank_transactions": [
                        {
                          "url": "https://api.freeagent.com/v2/bank_transactions/5",
                          "bank_transaction_explanations": []
                        }
                      ]
                    }
                    """);
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transaction_explanations")
            {
                return Ok("""
                    {
                      "bank_transaction_explanations": [
                        {
                          "url": "https://api.freeagent.com/v2/bank_transaction_explanations/1",
                          "bank_transaction": "https://api.freeagent.com/v2/bank_transactions/5",
                          "type": "Payment",
                          "entry_type": "Accommodation",
                          "gross_value": "-1.0",
                          "category": "https://api.freeagent.com/v2/categories/601"
                        },
                        {
                          "url": "https://api.freeagent.com/v2/bank_transaction_explanations/2",
                          "bank_transaction": "https://api.freeagent.com/v2/bank_transactions/99",
                          "type": "Payment",
                          "entry_type": "Accommodation",
                          "gross_value": "-2.0",
                          "category": "https://api.freeagent.com/v2/categories/601"
                        }
                      ]
                    }
                    """);
            }

            throw new InvalidOperationException($"Unexpected request: {request.RequestUri}");
        });

        var activity = await service.LoadCompanyBankActivityAsync(new CompanyBankActivityLoadOptions
        {
            View = BankTransactionView.Unexplained,
        });

        Assert.Single(activity.BankTransactionExplanations);
        Assert.Equal(5, activity.BankTransactionExplanations[0].BankTransactionId);
    }

    [Fact]
    public async Task LoadCompanyBankActivityAsync_ForwardsDateAndUpdatedSinceFilters()
    {
        var updatedSince = new DateTimeOffset(2020, 7, 1, 12, 0, 0, TimeSpan.Zero);
        var service = CreateService(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/v2/bank_accounts")
            {
                return Ok("""{ "bank_accounts": [ { "url": "https://api.freeagent.com/v2/bank_accounts/1" } ] }""");
            }

            var query = request.RequestUri.Query;
            if (request.RequestUri.AbsolutePath == "/v2/bank_transactions"
                || request.RequestUri.AbsolutePath == "/v2/bank_transaction_explanations")
            {
                Assert.Contains("from_date=2020-07-01", query, StringComparison.Ordinal);
                Assert.Contains("to_date=2020-07-31", query, StringComparison.Ordinal);
                Assert.Contains("updated_since=", query, StringComparison.Ordinal);
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transactions")
            {
                return Ok("""{ "bank_transactions": [] }""");
            }

            return Ok("""{ "bank_transaction_explanations": [] }""");
        });

        await service.LoadCompanyBankActivityAsync(new CompanyBankActivityLoadOptions
        {
            FromDate = new DateOnly(2020, 7, 1),
            ToDate = new DateOnly(2020, 7, 31),
            UpdatedSince = updatedSince,
        });
    }

    [Fact]
    public async Task LoadCompanyBankActivityAsync_SecondAccountFailure_ThrowsWithoutPartialResult()
    {
        var service = CreateService(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/v2/bank_accounts")
            {
                return Ok("""
                    {
                      "bank_accounts": [
                        { "url": "https://api.freeagent.com/v2/bank_accounts/1" },
                        { "url": "https://api.freeagent.com/v2/bank_accounts/2" }
                      ]
                    }
                    """);
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transactions")
            {
                if (request.RequestUri.Query.Contains("bank_accounts%2F2", StringComparison.Ordinal))
                {
                    return new HttpResponseMessage(HttpStatusCode.InternalServerError);
                }

                return Ok("""{ "bank_transactions": [ { "url": "https://api.freeagent.com/v2/bank_transactions/1" } ] }""");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transaction_explanations")
            {
                return Ok("""{ "bank_transaction_explanations": [] }""");
            }

            throw new InvalidOperationException($"Unexpected request: {request.RequestUri}");
        });

        await Assert.ThrowsAnyAsync<Exception>(() => service.LoadCompanyBankActivityAsync(new CompanyBankActivityLoadOptions
        {
            Sections = CompanyBankActivitySections.Transactions | CompanyBankActivitySections.Explanations,
        }));
    }

    [Fact]
    public async Task LoadCompanyBankActivityAsync_CompleteNestedExplanations_SkipsExplanationList()
    {
        var sawExplanations = false;
        var service = CreateService(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/v2/bank_accounts")
            {
                return Ok("""{ "bank_accounts": [ { "url": "https://api.freeagent.com/v2/bank_accounts/1" } ] }""");
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transactions")
            {
                return Ok("""
                    {
                      "bank_transactions": [
                        {
                          "url": "https://api.freeagent.com/v2/bank_transactions/8",
                          "bank_transaction_explanations": [
                            {
                              "url": "https://api.freeagent.com/v2/bank_transaction_explanations/20",
                              "bank_transaction": "https://api.freeagent.com/v2/bank_transactions/8",
                              "type": "Payment",
                              "entry_type": "Accommodation",
                              "gross_value": "-100.0",
                              "category": "https://api.freeagent.com/v2/categories/601"
                            }
                          ]
                        }
                      ]
                    }
                    """);
            }

            if (request.RequestUri.AbsolutePath == "/v2/bank_transaction_explanations")
            {
                sawExplanations = true;
            }

            throw new InvalidOperationException($"Unexpected request: {request.RequestUri}");
        });

        var activity = await service.LoadCompanyBankActivityAsync();

        Assert.False(sawExplanations);
        Assert.Single(activity.BankTransactionExplanations);
        Assert.Equal(20, activity.BankTransactionExplanations[0].ResourceId);
    }

    private static HttpResponseMessage Ok(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json),
    };

    private static BankTransactionsService CreateService(
        Func<HttpRequestMessage, HttpResponseMessage> route,
        int maxRequests = 32)
    {
        var handler = new QueueHttpMessageHandler(
            Enumerable.Repeat(route, maxRequests).ToArray());

        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.freeagent.com/v2/"),
        };

        var client = new FreeAgentHttpClient(
            httpClient,
            "test-token",
            new FreeAgentHttpClientOptions { MinimumRequestSpacing = TimeSpan.Zero });

        return new BankTransactionsService(client);
    }

}
