namespace ordination_test;

using Microsoft.EntityFrameworkCore;

using Service;
using Data;
using shared.Model;

[TestClass]
public class ServiceTest
{
    private OrdinationContext context = null!;
    private DataService service = null!;

    [TestInitialize]
    public void SetupBeforeEachTest()
    {
        // Ny database for hver test, så testene ikke påvirker hinanden
        var optionsBuilder = new DbContextOptionsBuilder<OrdinationContext>();
        optionsBuilder.UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString());
        context = new OrdinationContext(optionsBuilder.Options);
        service = new DataService(context);
        service.SeedData();
    }

    [TestMethod]
    public void PatientsExist()
    {
        Assert.IsNotNull(service.GetPatienter());
    }

    // ---------- Opret ordinationer ----------

    [TestMethod]
    public void OpretDagligFast()
    {
        Patient patient = service.GetPatienter().First();
        Laegemiddel lm = service.GetLaegemidler().First();

        Assert.AreEqual(1, service.GetDagligFaste().Count());

        service.OpretDagligFast(patient.PatientId, lm.LaegemiddelId,
            2, 2, 1, 0, DateTime.Now, DateTime.Now.AddDays(3));

        Assert.AreEqual(2, service.GetDagligFaste().Count());
    }

    [TestMethod]
    public void OpretPN_GemmesPaaPatient()
    {
        Patient patient = service.GetPatienter().First();
        Laegemiddel lm = service.GetLaegemidler().First();
        int foer = patient.ordinationer.Count;

        PN pn = service.OpretPN(patient.PatientId, lm.LaegemiddelId, 2,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 5));

        Assert.AreEqual(foer + 1, service.GetPatienter().First().ordinationer.Count);
        Assert.AreEqual(2, pn.antalEnheder);
    }

    [TestMethod]
    public void OpretDagligSkaev_GemmerDoser()
    {
        Patient patient = service.GetPatienter().First();
        Laegemiddel lm = service.GetLaegemidler().First();
        Dosis[] doser = {
            new Dosis(shared.Util.CreateTimeOnly(9, 30, 0), 2),
            new Dosis(shared.Util.CreateTimeOnly(13, 30, 0), 1)
        };

        DagligSkæv o = service.OpretDagligSkaev(patient.PatientId, lm.LaegemiddelId, doser,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 3));

        Assert.AreEqual(2, o.doser.Count);
        Assert.AreEqual(3, o.doegnDosis());
        Assert.AreEqual(2, service.GetDagligSkæve().Count());
    }

    // Exceptional flow fra use casen: startdato skal være før slutdato
    [TestMethod]
    [DataRow(0)]  // start = slut
    [DataRow(-1)] // start efter slut
    [ExpectedException(typeof(ArgumentException))]
    public void OpretPN_UgyldigPeriode_KasterException(int slutOffset)
    {
        Patient patient = service.GetPatienter().First();
        Laegemiddel lm = service.GetLaegemidler().First();
        var startDato = new DateTime(2026, 12, 5);

        service.OpretPN(patient.PatientId, lm.LaegemiddelId, 2, startDato, startDato.AddDays(slutOffset));
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void OpretDagligFast_UkendtPatient_KasterException()
    {
        Laegemiddel lm = service.GetLaegemidler().First();
        service.OpretDagligFast(-1, lm.LaegemiddelId, 1, 0, 0, 0,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 3));
    }

    // ---------- AnvendOrdination ----------

    [TestMethod]
    public void AnvendOrdination_RegistrererDatoKunIndenforPerioden()
    {
        // Seedet PN: 1/11 til 12/11 2026
        PN pn = service.GetPNs().First();

        service.AnvendOrdination(pn.OrdinationId, new Dato { dato = new DateTime(2026, 11, 5) });
        service.AnvendOrdination(pn.OrdinationId, new Dato { dato = new DateTime(2026, 11, 12) });

        Assert.AreEqual(1, service.GetPNs().First().getAntalGangeGivet());
    }

    // ---------- Anbefalet dosis (grænseværdier for vægt) ----------

    [TestMethod]
    [DataRow(24.9, 24.9)]  // let: faktor 1
    [DataRow(25.0, 50.0)]  // normal: faktor 2
    [DataRow(120.0, 240.0)] // normal: faktor 2
    [DataRow(120.1, 360.3)] // tung: faktor 3
    public void GetAnbefaletDosisPerDoegn_BrugerRigtigFaktor(double vaegt, double forventet)
    {
        var patient = new Patient("010101-0101", "Test", vaegt);
        var lm = new Laegemiddel("Test", 1, 2, 3, "Styk");
        context.Patienter.Add(patient);
        context.Laegemiddler.Add(lm);
        context.SaveChanges();

        double resultat = service.GetAnbefaletDosisPerDøgn(patient.PatientId, lm.LaegemiddelId);

        Assert.AreEqual(forventet, resultat, 0.0001);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void TestAtKodenSmiderEnException()
    {
        service.GetAnbefaletDosisPerDøgn(-1, -1);
    }
}
