namespace NetDb.Example.Cli.Entity
{
    public record PersonEntity
    {
        public int Id
        {
            get; set;
        }
        public int GenderId { get; init; } = 1;
        public string? FirstName
        {
            get; init;
        }
        public string? LastName
        {
            get; init;
        }
        public DateTime BirthDate
        {
            get; init;
        }
    }
}
