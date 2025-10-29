using GameStore.Api.Data;
using GameStore.Api.Dtos;
using GameStore.Api.Entities;
using GameStore.Api.Mapping;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Api.Endpoints;

public static class GamesEndpoints
{
    public static RouteGroupBuilder MapGamesEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("games")
                        .WithParameterValidation();

        group.MapGet("/", async (GameStoreDbContext dbContext) =>
            await dbContext.Games
                    .Include(game => game.Genre)
                    .Select(game => game.ToSummaryDto())
                    .AsNoTracking()
                    .ToListAsync()
        );

        group.MapGet("/{id}", async (int id, GameStoreDbContext dbContext) =>
        {
            Game? game = await dbContext.Games.FindAsync(id);
            return game is null ? Results.NotFound(new Dictionary<string, string>{{"message", "No game found with ID: " + id}})
                                 : Results.Ok(game.ToGameDetailsDto());
        })
        .WithName("GetGameById");

        group.MapPost("/", async (CreateGameDto newGame, GameStoreDbContext dbContext) =>
        {
            Game game = newGame.ToEntity();

            dbContext.Games.Add(game);
            await dbContext.SaveChangesAsync();

            return Results.CreatedAtRoute("GetGameById", new { id = game.Id }, game.ToGameDetailsDto());
        });

        group.MapPut("/{id}", async (int id, UpdateGameDto updateGameDto, GameStoreDbContext dbContext) =>
        {
            Game? game = await dbContext.Games.FindAsync(id);
            if (game == null) return Results.NotFound();

            Genre? genre = dbContext.Genres.Find(updateGameDto.GenreId);
            if (genre == null) return Results.NotFound(new Dictionary<string, string> { { "error", "Invalid genre id" }});

            Game updatedGame = updateGameDto.ToUpdatedGame(id);
            dbContext.Entry(game)
                    .CurrentValues
                    .SetValues(updatedGame);
            await dbContext.SaveChangesAsync();

            return Results.NoContent();
        });

        group.MapDelete("/{id}", async (int id, GameStoreDbContext dbContext) =>
        {
            await dbContext.Games
                      .Where(game => game.Id == id)
                      .ExecuteDeleteAsync();

            return Results.NoContent();
        });

        return group;
    }
}
