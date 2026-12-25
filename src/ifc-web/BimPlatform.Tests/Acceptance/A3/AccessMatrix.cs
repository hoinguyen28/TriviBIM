namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Rules 2-5 for every endpoint below a project (rules 11-16) and of A4.1. An endpoint that is not listed here fails a test.</summary>
internal static class AccessMatrix
{
    public const string Project = "/api/v1/projects/{projectId}";

    public static readonly IReadOnlyList<EndpointAccess> Rows =
    [
        //                                                                                       mana- check- engi- view-  admin   admin  out-   not
        //                                                                                       ger   er     neer  er     session token  sider  signed in
        new("GET",     Project,                                                                 "200   200    200   200    200     404    404    401"),
        new("PUT",     Project,                                                                 "204   403    403   403    204     404    404    401"),
        new("DELETE",  Project,                                                                 "204   403    403   403    204     404    404    401"),
        new("GET",     Project + "/members",                                                    "200   200    200   200    200     404    404    401"),
        new("POST",    Project + "/members",                                                    "201   403    403   403    201     404    404    401"),
        new("PUT",     Project + "/members/{userId}",                                           "200   403    403   403    200     404    404    401"),
        new("DELETE",  Project + "/members/{userId}",                                           "204   403    403   403    204     404    404    401"),
        new("GET",     Project + "/models",                                                     "200   200    200   200    200     404    404    401"),
        new("POST",    Project + "/models",                                                     "201   403    201   403    201     404    404    401"),
        new("GET",     Project + "/models/{modelId}",                                           "200   200    200   200    200     404    404    401"),
        new("PUT",     Project + "/models/{modelId}",                                           "200   403    403   403    200     404    404    401"),
        new("DELETE",  Project + "/models/{modelId}",                                           "204   403    403   403    204     404    404    401"),
        new("GET",     Project + "/models/{modelId}/versions",                                  "200   200    200   200    200     404    404    401"),
        new("POST",    Project + "/models/{modelId}/versions",                                  "201   403    201   403    201     404    404    401"),
        new("GET",     Project + "/models/{modelId}/versions/{versionId}",                      "200   200    200   200    200     404    404    401"),
        new("DELETE",  Project + "/models/{modelId}/versions/{versionId}",                      "204   403    403   403    204     404    404    401"),
        new("GET",     Project + "/models/{modelId}/versions/{versionId}/download",             "200   200    200   200    200     404    404    401"),
        new("GET",     Project + "/models/{modelId}/versions/{versionId}/content",              "200   200    200   200    200     404    404    401"),
        new("GET",     Project + "/models/{modelId}/versions/{versionId}/content/elements",     "200   200    200   200    200     404    404    401"),
        new("GET",     Project + "/elements/{elementId}",                                       "200   200    200   200    200     404    404    401"),
    ];

    public static EndpointAccess Find(string method, string path) => Rows.Single(r => r.Method == method && r.Path == path);

    public static TheoryData<string, string> All => Select(_ => true);
    public static TheoryData<string, string> Changing => Select(r => r.ChangesData);
    public static TheoryData<string, string> WithBody => Select(r => r.Method is "POST" or "PUT");
    public static TheoryData<string, string> WithInnerId => Select(r => r.Tail.Contains('{'));

    private static TheoryData<string, string> Select(Func<EndpointAccess, bool> filter)
    {
        var data = new TheoryData<string, string>();
        foreach (var row in Rows.Where(filter))
            data.Add(row.Method, row.Path);
        return data;
    }
}
