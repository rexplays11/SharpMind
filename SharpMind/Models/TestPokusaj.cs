using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SharpMind.Models
{
    [Table("test_pokusaji")]
    public class TestPokusaj
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("test_pokusaj_id")]
        public int TestPokusajId { get; set; }

        [Required]
        [Column("korisnik_id")]
        public int KorisnikId { get; set; }

        [Required]
        [Column("nivo_id")]
        public int NivoId { get; set; }

        [Column("datum_kreiranja")]
        public DateTime DatumKreiranja { get; set; }

        [Column("datum_predaje")]
        public DateTime? DatumPredaje { get; set; }

        [Column("je_zavrsen")]
        public bool JeZavrsen { get; set; }

        [Column("je_polozen")]
        public bool? JePolozen { get; set; }

        [ForeignKey("KorisnikId")]
        public virtual Korisnik? Korisnik { get; set; }

        [ForeignKey("NivoId")]
        public virtual Nivo? Nivo { get; set; }

        public virtual ICollection<TestPokusajPitanje> Pitanja { get; set; } = new List<TestPokusajPitanje>();
    }

    [Table("test_pokusaj_pitanja")]
    public class TestPokusajPitanje
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("test_pokusaj_pitanje_id")]
        public int TestPokusajPitanjeId { get; set; }

        [Required]
        [Column("test_pokusaj_id")]
        public int TestPokusajId { get; set; }

        [Required]
        [Column("pitanje_id")]
        public int PitanjeId { get; set; }

        [Column("redni_broj")]
        public int RedniBroj { get; set; }

        [ForeignKey("TestPokusajId")]
        public virtual TestPokusaj? TestPokusaj { get; set; }

        [ForeignKey("PitanjeId")]
        public virtual Pitanje? Pitanje { get; set; }
    }
}