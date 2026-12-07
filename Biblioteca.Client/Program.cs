using BibliotecaGrpc;
using Grpc.Core;
using Grpc.Net.Client;

const string Address = "https://localhost:7043";
var readerId = 5;
var top = 3;
if (args.Length > 0 && !int.TryParse(args[0], out readerId))
{
    Console.Error.WriteLine("ReaderId trebuie să fie un număr întreg.");
    return;
}
if (args.Length > 1 && !int.TryParse(args[1], out top))
{
    Console.Error.WriteLine("Top trebuie să fie un număr întreg.");
    return;
}
const int TestReaderId = 900;

using var channel = GrpcChannel.ForAddress(Address);
var client = new Recommender.RecommenderClient(channel);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1 Unary · 2 Server streaming · 3 Client streaming · 0 Ieșire");
    Console.Write("> ");
    var choice = Console.ReadLine();
    try
    {
        switch (choice)
        {
            case "1": await Unary(); break;
            case "2": await ServerStreaming(); break;
            case "3": await ClientStreaming(); break;
            case "0": return;
        }
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"RpcException: {ex.StatusCode} · {ex.Status.Detail}");
    }
}

async Task Unary()
{
    var reply = await client.RecommendAsync(new RecommendRequest { ReaderId = readerId, Top = top });
    foreach (var book in reply.Books)
        Console.WriteLine($"{book.BookId,3}  {book.Title,-40} {book.Score,5:0.00} {book.Label}");
}

async Task ServerStreaming()
{
    using var call = client.StreamRecommendations(new RecommendRequest { ReaderId = readerId, Top = top });
    await foreach (var book in call.ResponseStream.ReadAllAsync())
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {book.Title,-40} {book.Score,5:0.00} {book.Label}");
}

async Task ClientStreaming()
{
    var ratings = new[] { (3, 5), (12, 4), (25, 2), (7, 9) };

    using var call = client.RateBooks();
    foreach (var (bookId, stars) in ratings)
        await call.RequestStream.WriteAsync(
            new RatingInput { ReaderId = TestReaderId, BookId = bookId, Stars = stars });
    await call.RequestStream.CompleteAsync();

    RateSummary summary = await call.ResponseAsync;
    Console.WriteLine($"Salvate: {summary.Saved} · Respinse: {summary.Rejected} · Media: {summary.Average:0.00}");
}
