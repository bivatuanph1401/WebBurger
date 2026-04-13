using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BanHang.Data;
using BanHang.Models;

namespace BanHang.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ProductApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/ProductApi
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MatHang>>> GetMatHangs()
        {
            return await _context.MatHangs.ToListAsync();
        }

        // GET: api/ProductApi/5
        [HttpGet("{id}")]
        public async Task<ActionResult<MatHang>> GetMatHang(int id)
        {
            var matHang = await _context.MatHangs.FindAsync(id);

            if (matHang == null)
            {
                return NotFound();
            }

            return matHang;
        }

        // PUT: api/ProductApi/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutMatHang(int id, MatHang matHang)
        {
            if (id != matHang.Id)
            {
                return BadRequest();
            }

            _context.Entry(matHang).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MatHangExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/ProductApi
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<MatHang>> PostMatHang(MatHang matHang)
        {
            _context.MatHangs.Add(matHang);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetMatHang", new { id = matHang.Id }, matHang);
        }

        // DELETE: api/ProductApi/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMatHang(int id)
        {
            var matHang = await _context.MatHangs.FindAsync(id);
            if (matHang == null)
            {
                return NotFound();
            }

            _context.MatHangs.Remove(matHang);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool MatHangExists(int id)
        {
            return _context.MatHangs.Any(e => e.Id == id);
        }
    }
}
