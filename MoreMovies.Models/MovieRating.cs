using System.ComponentModel.DataAnnotations;

namespace MoreMovies.Models;

/// <summary>A user's current rating for one movie.</summary>
public class MovieRating
{
    public int MovieId { get; set; }

    [Required]
    [StringLength(450)]
    public string UserId { get; set; }

    [Range(1, 5)]
    public int Value { get; set; }
}
