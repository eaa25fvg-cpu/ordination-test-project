namespace shared.Model;

public class PN : Ordination {
	public double antalEnheder { get; set; }
    public List<Dato> dates { get; set; } = new List<Dato>();

    public PN (DateTime startDen, DateTime slutDen, double antalEnheder, Laegemiddel laegemiddel) : base(laegemiddel, startDen, slutDen) {
		this.antalEnheder = antalEnheder;
	}

    public PN() : base(null!, new DateTime(), new DateTime()) {
    }

    /// <summary>
    /// Registrerer at der er givet en dosis på dagen givesDen
    /// Returnerer true hvis givesDen er inden for ordinationens gyldighedsperiode og datoen huskes
    /// Returner false ellers og datoen givesDen ignoreres
    /// </summary>
    public bool givDosis(Dato givesDen) {
        DateTime dag = givesDen.dato.Date;
        // Der gives ikke medicin på slutdatoen: startdato inklusiv, slutdato eksklusiv.
        if (dag >= startDen.Date && dag < slutDen.Date) {
            dates.Add(givesDen);
            return true;
        }
        return false;
    }

    /// <summary>
    /// (antal gange ordinationen er anvendt * antal enheder) / (antal dage mellem første og sidste givning).
    /// Både første og sidste dag er inklusive. Returnerer 0 hvis ordinationen ikke er anvendt.
    /// </summary>
    public override double doegnDosis() {
        if (dates.Count == 0) {
            return 0;
        }
        DateTime første = dates.Min(d => d.dato).Date;
        DateTime sidste = dates.Max(d => d.dato).Date;
        int dage = (sidste - første).Days + 1;
        return (getAntalGangeGivet() * antalEnheder) / dage;
    }


    public override double samletDosis() {
        return dates.Count() * antalEnheder;
    }

    public int getAntalGangeGivet() {
        return dates.Count();
    }

	public override String getType() {
		return "PN";
	}
}
