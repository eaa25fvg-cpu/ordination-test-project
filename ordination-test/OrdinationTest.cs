namespace ordination_test;

using shared.Model;
using static shared.Util;

[TestClass]
public class OrdinationTest
{
    private readonly Laegemiddel lm = new Laegemiddel("Paracetamol", 1, 1.5, 2, "Ml");
    private readonly DateTime start = new DateTime(2026, 11, 1);

    // ---------- Ordination.antalDage ----------

    [TestMethod]
    public void AntalDage_StartInklusivSlutEksklusiv()
    {
        var o = new DagligFast(start, start.AddDays(3), lm, 1, 0, 0, 0);
        Assert.AreEqual(3, o.antalDage());
    }

    [TestMethod]
    public void AntalDage_IgnorererKlokkeslaet()
    {
        var o = new DagligFast(start.AddHours(22), start.AddDays(1).AddHours(1), lm, 1, 0, 0, 0);
        Assert.AreEqual(1, o.antalDage());
    }

    // ---------- DagligFast ----------

    [TestMethod]
    public void DagligFast_DoegnOgSamletDosis()
    {
        // Eksempel fra opgaven: morgen 2, middag 1, nat 1
        var o = new DagligFast(start, start.AddDays(3), lm, 2, 1, 0, 1);
        Assert.AreEqual(4, o.doegnDosis());
        Assert.AreEqual(12, o.samletDosis());
        Assert.AreEqual("DagligFast", o.getType());
    }

    // ---------- DagligSkæv ----------

    [TestMethod]
    public void DagligSkaev_DoegnOgSamletDosis()
    {
        // Eksempel fra opgaven: 6 doser, 2 1 2 1 2 1
        var o = new DagligSkæv(start, start.AddDays(2), lm);
        double[] antal = { 2, 1, 2, 1, 2, 1 };
        int[] timer = { 9, 10, 13, 14, 19, 20 };
        for (int i = 0; i < antal.Length; i++)
            o.opretDosis(CreateTimeOnly(timer[i], 30, 0), antal[i]);

        Assert.AreEqual(6, o.doser.Count);
        Assert.AreEqual(9, o.doegnDosis());
        Assert.AreEqual(18, o.samletDosis());
    }

    [TestMethod]
    public void DagligSkaev_UdenDoser_GiverNul()
    {
        var o = new DagligSkæv(start, start.AddDays(2), lm);
        Assert.AreEqual(0, o.doegnDosis());
        Assert.AreEqual(0, o.samletDosis());
    }

    // ---------- PN.givDosis (grænseværdier) ----------

    [TestMethod]
    [DataRow(-1, false)] // dagen før start
    [DataRow(0, true)]   // startdato (inklusiv)
    [DataRow(9, true)]   // dagen før slut
    [DataRow(10, false)] // slutdato (eksklusiv)
    public void PN_GivDosis_Graensevaerdier(int dageEfterStart, bool forventet)
    {
        var pn = new PN(start, start.AddDays(10), 2, lm);
        bool resultat = pn.givDosis(new Dato { dato = start.AddDays(dageEfterStart) });

        Assert.AreEqual(forventet, resultat);
        Assert.AreEqual(forventet ? 1 : 0, pn.getAntalGangeGivet());
    }

    // ---------- PN.doegnDosis / samletDosis ----------

    [TestMethod]
    public void PN_DoegnDosis_FoersteOgSidsteDagInklusive()
    {
        var pn = new PN(start, start.AddDays(10), 2, lm);
        pn.givDosis(new Dato { dato = start });
        pn.givDosis(new Dato { dato = start });           // samme dag to gange er tilladt
        pn.givDosis(new Dato { dato = start.AddDays(4) });

        // (3 gange * 2 enheder) / 5 dage
        Assert.AreEqual(1.2, pn.doegnDosis(), 0.0001);
        Assert.AreEqual(6, pn.samletDosis());
    }

    [TestMethod]
    public void PN_IkkeAnvendt_GiverNul()
    {
        var pn = new PN(start, start.AddDays(10), 2, lm);
        Assert.AreEqual(0, pn.doegnDosis());
        Assert.AreEqual(0, pn.samletDosis());
    }
}
