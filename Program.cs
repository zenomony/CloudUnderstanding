using System.Text;
using System.Text.RegularExpressions;
using CloudUnderstanding.Services;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using Serilog;

const string ApplicationName = "CloudUnderstanding";
const string TestAddress = "tiptonhw@gmail.com";

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File(
        "logs/log-.txt",
        rollingInterval: RollingInterval.Day)
    .CreateLogger();

Log.Information("Applcation Started.");

string[] scopes =
{
    GmailService.Scope.GmailModify
};

using var stream = new FileStream(
    "credentials.json",
    FileMode.Open,
    FileAccess.Read);

var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
    GoogleClientSecrets.FromStream(stream).Secrets,
    scopes,
    "user",
    CancellationToken.None,
    new FileDataStore("token.json", true));

var gmailService = new GmailService(
    new BaseClientService.Initializer
    {
        HttpClientInitializer = credential,
        ApplicationName = ApplicationName
    });
Log.Information("Connected to gmail.");

// Console.WriteLine("Connected to Gmail.");
Console.WriteLine("====================================================");
Console.WriteLine();

// Main Logic

var request = gmailService.Users.Messages.List("me");
request.Q = "is:unread";

var response = await request.ExecuteAsync();

await ReadMessagesAndRespond(response);

// Reads messages from a given request response and calls the autorespond method if neccessary.
async Task ReadMessagesAndRespond(ListMessagesResponse? response)
{
    int foundMessages = response?.Messages?.Count ?? 0;
    //Console.WriteLine($"Messages Found: {response?.Messages?.Count ?? 0}");
    Log.Information("Unread Messages Found: {numMessages}", foundMessages);
    Console.WriteLine();

    if (response?.Messages != null)
    {
        foreach (var message in response.Messages)
        {
            var fullMessage = await gmailService.Users.Messages.Get("me", message.Id).ExecuteAsync();

            string subject = "(No Subject)";
            string from = "(Unknown Sender)";

            foreach (var header in fullMessage.Payload.Headers)
            {
                if (header.Name == "Subject")
                    subject = header.Value;

                if (header.Name == "From")
                    from = header.Value;
            }

            string senderEmail = from;
            var match = Regex.Match(from, @"<(.+?)>");

            if (match.Success)
            {
                senderEmail = match.Groups[1].Value;
            }

            //Console.WriteLine($"Sender: {senderEmail}");
            
            if(senderEmail.Equals(
                TestAddress,
                StringComparison.OrdinalIgnoreCase))
            {
                Log.Information("Email Recieved from sender: {sender}.", senderEmail);

                await AutoRespond(message, senderEmail);
            }
        }
    }
}

// Send a test email
static Message CreateEmailMessage(string to, string subject, string body)
{
    var messageText =
        $"To: {to}\r\n" +
        $"Subject: {subject}\r\n" +
        "Content-Type: text/plain; charset=utf-8\r\n" +
        "\r\n" +
        body;

    var bytes = Encoding.UTF8.GetBytes(messageText);

    return new Message
    {
        Raw = Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .Replace("=", "")
    };
}

// Auto respond when correct email is found.
async Task AutoRespond(Message message, string senderEmail)
{
    // Generate a new candidate identifier via the Candidate Service.
    string candidateID = GenerateID(senderEmail);

    // The text of the email we will be responding to.
    string responseText = "Thank you for emailing the inbox.\n\n" +
        "Your candidate ID is : " + candidateID + "\n\n";

    // Create the email and send it.
    var reply = CreateEmailMessage(
        senderEmail,
        "Auto Response Test Email",
        responseText);

    await gmailService.Users.Messages.Send(reply, "me").ExecuteAsync();
    Log.Information("Response sent to: {respondee}", senderEmail);

    // Mark the email we responded to as read.
    var modifyRequest = new ModifyMessageRequest
    {
        RemoveLabelIds = new List<string>
        {
            "UNREAD"
        }
    };

    await gmailService.Users.Messages.Modify(modifyRequest, "me",message.Id).ExecuteAsync();
    Log.Information("Email marked as Read.");
}

// Generate a new candidate Id
static String GenerateID(string sender)
{
    var candidateService = new CandidateService();
    string candidateId = candidateService.GetOrCreateCandidateId(sender);
    return candidateId;
}