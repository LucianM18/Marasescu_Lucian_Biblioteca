using Biblioteca.Models;
using Biblioteca.Services;
using BibliotecaGrpc;
using Grpc.Core;

public class RecommenderGrpcService(
    RecommendationService recs,
    LibraryContext db,
    ILogger<RecommenderGrpcService> logger) : Recommender.RecommenderBase
{
    public override async Task<RecommendReply> Recommend(
        RecommendRequest request, ServerCallContext context)
    {
        Validate(request);

        var list = await recs.RecommendAsync(
            request.ReaderId, request.Top, context.CancellationToken);

        var reply = new RecommendReply();
        reply.Books.AddRange(list.Select(ToMessage));
        return reply;
    }

    public override async Task StreamRecommendations(
        RecommendRequest request,
        IServerStreamWriter<BookScore> responseStream,
        ServerCallContext context)
    {
        Validate(request);

        var list = await recs.RecommendAsync(
            request.ReaderId, request.Top, context.CancellationToken);

        foreach (var recommendation in list)
        {
            await responseStream.WriteAsync(ToMessage(recommendation));
            await Task.Delay(500, context.CancellationToken);
        }
    }

    public override async Task<RateSummary> RateBooks(
        IAsyncStreamReader<RatingInput> requestStream, ServerCallContext context)
    {
        int saved = 0, rejected = 0;
        double sum = 0;

        await foreach (var input in requestStream.ReadAllAsync(context.CancellationToken))
        {
            if (input.Stars is < 1 or > 5)
            {
                rejected++;
                continue;
            }

            db.Rating.Add(new Rating
            {
                ReaderId = input.ReaderId,
                BookID = input.BookId,
                Stars = input.Stars,
                CreatedAt = DateTime.UtcNow
            });
            saved++;
            sum += input.Stars;
        }

        await db.SaveChangesAsync(context.CancellationToken);
        logger.LogInformation("RateBooks: {Saved} salvate, {Rejected} respinse", saved, rejected);

        return new RateSummary
        {
            Saved = saved,
            Rejected = rejected,
            Average = saved == 0 ? 0 : sum / saved
        };
    }

    private static void Validate(RecommendRequest request)
    {
        if (request.ReaderId <= 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "reader_id trebuie să fie un număr pozitiv."));
        if (request.Top > 20)
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "top poate fi cel mult 20."));
    }

    private static BookScore ToMessage(RecommendationResult r) => new()
    {
        BookId = r.BookId,
        Title = r.Title,
        Score = r.Score,
        Fallback = r.Fallback,
        Label = r.Fallback ? "Populară (cititor nou)"
            : r.Score >= 4.0f ? "Foarte recomandată"
            : r.Score >= 3.0f ? "Recomandată" : "Neutră"
    };
}
