import React, { useState } from 'react';
import {
  AlertCircle,
  Calculator,
  Calendar,
  Cpu,
  Edit3,
  HeartPulse,
  PawPrint,
  Plus,
  Power,
  Scale,
  Syringe,
  X,
} from 'lucide-react';
import { portalApi } from '../api/client';
import type { CreatePetPayload, PetDto, UpdatePetPayload } from '../types/portal';
import { AnimatedPetAvatar } from './AnimatedPets';

interface PetsViewProps {
  customerId: number;
  pets: PetDto[];
  onRefresh: () => Promise<void>;
  onStartQuoteForPet: (petId: number) => void;
}

const DOG_BREEDS = ['Golden Retriever', 'Labrador Retriever', 'German Shepherd', 'French Bulldog', 'Beagle', 'Poodle', 'Mixed Breed'];
const CAT_BREEDS = ['Persian', 'Maine Coon', 'Siamese', 'British Shorthair', 'Ragdoll', 'Domestic Shorthair'];

const emptyPetForm = (): UpdatePetPayload => ({
  petName: '',
  species: 'Dog',
  breed: '',
  dateOfBirth: '2022-05-01',
  gender: 'Male',
  hasPreExistingCondition: false,
  isActive: true,
  weight: 12,
  vaccinationStatus: 'UpToDate',
  microchipNumber: '',
  color: 'Golden',
});

export const PetsView: React.FC<PetsViewProps> = ({
  customerId,
  pets,
  onRefresh,
  onStartQuoteForPet,
}) => {
  const [modalOpen, setModalOpen] = useState(false);
  const [editingPet, setEditingPet] = useState<PetDto | null>(null);
  const [form, setForm] = useState<UpdatePetPayload>(emptyPetForm());
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [speciesFilter, setSpeciesFilter] = useState<string>('All');

  const openAdd = () => {
    setEditingPet(null);
    setForm(emptyPetForm());
    setError(null);
    setModalOpen(true);
  };

  const openEdit = (pet: PetDto) => {
    setEditingPet(pet);
    setForm({
      petName: pet.petName,
      species: pet.species,
      breed: pet.breed,
      dateOfBirth: pet.dateOfBirth ? pet.dateOfBirth.slice(0, 10) : '2022-01-01',
      gender: pet.gender || 'Unknown',
      hasPreExistingCondition: pet.hasPreExistingCondition,
      isActive: pet.isActive,
      weight: pet.weight ?? 0,
      vaccinationStatus: pet.vaccinationStatus || 'UpToDate',
      microchipNumber: pet.microchipNumber || '',
      color: pet.color || 'Unknown',
    });
    setError(null);
    setModalOpen(true);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);
    try {
      const payload: CreatePetPayload = {
        petName: form.petName.trim(),
        species: form.species,
        breed: form.breed.trim(),
        dateOfBirth: `${form.dateOfBirth}T00:00:00`,
        gender: form.gender,
        hasPreExistingCondition: form.hasPreExistingCondition,
        weight: Number(form.weight) || 0,
        vaccinationStatus: form.vaccinationStatus,
        microchipNumber: form.microchipNumber.trim(),
        color: form.color.trim() || 'Unknown',
      };

      if (editingPet) {
        await portalApi.updatePet(customerId, editingPet.petId, {
          ...payload,
          isActive: form.isActive,
        });
      } else {
        await portalApi.addPet(customerId, payload);
      }

      setModalOpen(false);
      await onRefresh();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save pet.');
    } finally {
      setSaving(false);
    }
  };

  const handleDeactivate = async (pet: PetDto) => {
    if (!confirm(`Deactivate ${pet.petName}? Existing historical policies and claims remain safe.`)) return;
    try {
      await portalApi.deactivatePet(customerId, pet.petId);
      await onRefresh();
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Unable to deactivate pet.');
    }
  };

  const filteredPets = pets.filter((p) =>
    speciesFilter === 'All' ? true : p.species.toLowerCase() === speciesFilter.toLowerCase()
  );

  const breedSuggestions = form.species === 'Cat' ? CAT_BREEDS : DOG_BREEDS;

  return (
    <div className="space-y-6 animate-slide-up">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold text-slate-900 flex items-center gap-2">
            <PawPrint className="w-6 h-6 text-[#FF6B4A]" />
            My Enrolled Pets
          </h1>
          <p className="text-sm text-slate-500">
            Add new furry family members, update health &amp; microchip records, or start an insurance quote.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <div className="bg-white border border-slate-200 rounded-xl p-1 inline-flex">
            {['All', 'Dog', 'Cat'].map((sp) => (
              <button
                key={sp}
                onClick={() => setSpeciesFilter(sp)}
                className={`px-3 py-1.5 rounded-lg text-xs font-bold transition cursor-pointer ${
                  speciesFilter === sp
                    ? 'bg-[#0F4C5C] text-white'
                    : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                {sp}
              </button>
            ))}
          </div>

          <button
            onClick={openAdd}
            className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl bg-[#FF6B4A] hover:bg-[#ea5838] text-white font-bold text-sm shadow-md shadow-[#FF6B4A]/25 transition cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            Add Pet
          </button>
        </div>
      </div>

      {/* Pet Cards Grid */}
      {filteredPets.length === 0 ? (
        <div className="bg-white rounded-3xl border border-dashed border-slate-300 p-12 text-center">
          <div className="mx-auto w-fit mb-4">
            <AnimatedPetAvatar species="Dog" size="lg" />
          </div>
          <h3 className="text-lg font-extrabold text-slate-900 mb-1">No pets found</h3>
          <p className="text-sm text-slate-500 mb-5">
            Add your dog or cat to unlock instant personalized quotes and policy protection.
          </p>
          <button
            onClick={openAdd}
            className="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-[#0F4C5C] text-white font-bold text-sm cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            Add Your First Pet
          </button>
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-5">
          {filteredPets.map((pet) => (
            <div
              key={pet.petId}
              className={`bg-white rounded-3xl border p-6 shadow-sm hover:shadow-lg transition-all flex flex-col justify-between ${
                pet.isActive ? 'border-slate-200/90' : 'border-slate-200 opacity-75 bg-slate-50/70'
              }`}
            >
              <div>
                <div className="flex items-start justify-between gap-3 mb-4">
                  <div className="flex items-center gap-3.5">
                    <AnimatedPetAvatar species={pet.species} size="md" />
                    <div>
                      <div className="flex items-center gap-2">
                        <h3 className="text-lg font-extrabold text-slate-900">{pet.petName}</h3>
                        <span
                          className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                            pet.isActive
                              ? 'bg-emerald-100 text-emerald-700'
                              : 'bg-slate-200 text-slate-600'
                          }`}
                        >
                          {pet.isActive ? 'Active' : 'Inactive'}
                        </span>
                      </div>
                      <p className="text-xs font-semibold text-slate-500">
                        {pet.species} &bull; {pet.breed || 'Mixed'}
                      </p>
                    </div>
                  </div>

                  <span
                    className={`px-2.5 py-1 rounded-full text-[10px] font-bold ${
                      pet.policyStatus === 'Active'
                        ? 'bg-teal-100 text-[#0F4C5C]'
                        : pet.policyStatus === 'Expiring Soon'
                        ? 'bg-amber-100 text-amber-800'
                        : 'bg-slate-100 text-slate-600'
                    }`}
                  >
                    {pet.policyStatus}
                  </span>
                </div>

                <div className="grid grid-cols-2 gap-2.5 text-xs bg-slate-50 rounded-2xl p-3.5 border border-slate-100 mb-4">
                  <div className="flex items-center gap-2 text-slate-700">
                    <Calendar className="w-3.5 h-3.5 text-[#0F4C5C]" />
                    <span>
                      <strong>{pet.ageInYears} yrs</strong> ({pet.gender})
                    </span>
                  </div>
                  <div className="flex items-center gap-2 text-slate-700">
                    <Scale className="w-3.5 h-3.5 text-[#0F4C5C]" />
                    <span>
                      <strong>{pet.weight || 0}</strong> kg &bull; {pet.color}
                    </span>
                  </div>
                  <div className="flex items-center gap-2 text-slate-700">
                    <Syringe className="w-3.5 h-3.5 text-emerald-600" />
                    <span>Vax: {pet.vaccinationStatus || 'Unknown'}</span>
                  </div>
                  <div className="flex items-center gap-2 text-slate-700">
                    <Cpu className="w-3.5 h-3.5 text-slate-500" />
                    <span className="truncate">{pet.microchipNumber || 'No microchip'}</span>
                  </div>
                </div>

                {pet.hasPreExistingCondition && (
                  <div className="mb-4 inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-amber-50 border border-amber-200 text-amber-800 text-[11px] font-semibold">
                    <HeartPulse className="w-3.5 h-3.5" />
                    Pre-existing condition noted
                  </div>
                )}
              </div>

              <div className="flex items-center gap-2 pt-3 border-t border-slate-100">
                <button
                  onClick={() => openEdit(pet)}
                  className="flex-1 inline-flex items-center justify-center gap-1.5 py-2 px-3 rounded-xl border border-slate-200 hover:bg-slate-50 text-slate-700 font-bold text-xs transition cursor-pointer"
                >
                  <Edit3 className="w-3.5 h-3.5" />
                  Edit Pet
                </button>
                <button
                  onClick={() => onStartQuoteForPet(pet.petId)}
                  className="flex-1 inline-flex items-center justify-center gap-1.5 py-2 px-3 rounded-xl bg-[#0F4C5C] hover:bg-[#09323D] text-white font-bold text-xs transition cursor-pointer"
                >
                  <Calculator className="w-3.5 h-3.5" />
                  Get Quote
                </button>
                {pet.isActive && (
                  <button
                    onClick={() => handleDeactivate(pet)}
                    title="Deactivate pet"
                    className="p-2 rounded-xl border border-slate-200 hover:bg-rose-50 hover:border-rose-200 text-slate-500 hover:text-rose-600 transition cursor-pointer"
                  >
                    <Power className="w-3.5 h-3.5" />
                  </button>
                )}
              </div>
            </div>
          ))}
        </div>
      )}

      {/* Add / Edit Pet Modal */}
      {modalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-900/50 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-white rounded-3xl border border-slate-200 shadow-2xl w-full max-w-xl max-h-[92vh] overflow-y-auto p-6 sm:p-8 animate-slide-up">
            <div className="flex items-center justify-between mb-5">
              <div className="flex items-center gap-3">
                <AnimatedPetAvatar species={form.species} size="sm" />
                <div>
                  <h2 className="text-xl font-extrabold text-slate-900">
                    {editingPet ? `Edit ${editingPet.petName}` : 'Add a New Pet'}
                  </h2>
                  <p className="text-xs text-slate-500">Saved directly to Supabase Pets table</p>
                </div>
              </div>
              <button
                onClick={() => setModalOpen(false)}
                className="p-2 rounded-xl hover:bg-slate-100 text-slate-500 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {error && (
              <div className="mb-4 p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs flex items-center gap-2">
                <AlertCircle className="w-4 h-4 shrink-0" />
                <span>{error}</span>
              </div>
            )}

            <form onSubmit={handleSubmit} className="space-y-4">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Pet Name *
                  </label>
                  <input
                    type="text"
                    required
                    value={form.petName}
                    onChange={(e) => setForm({ ...form, petName: e.target.value })}
                    placeholder="Bruno / Petty"
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/60 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Species *
                  </label>
                  <select
                    value={form.species}
                    onChange={(e) => setForm({ ...form, species: e.target.value })}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/60 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  >
                    <option value="Dog">Dog</option>
                    <option value="Cat">Cat</option>
                    <option value="Other">Other</option>
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Breed *
                  </label>
                  <input
                    type="text"
                    required
                    list="breed-options"
                    value={form.breed}
                    onChange={(e) => setForm({ ...form, breed: e.target.value })}
                    placeholder="Golden Retriever / Persian"
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/60 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  />
                  <datalist id="breed-options">
                    {breedSuggestions.map((b) => (
                      <option key={b} value={b} />
                    ))}
                  </datalist>
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Date of Birth *
                  </label>
                  <input
                    type="date"
                    required
                    max={new Date().toISOString().slice(0, 10)}
                    value={form.dateOfBirth}
                    onChange={(e) => setForm({ ...form, dateOfBirth: e.target.value })}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/60 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Gender
                  </label>
                  <select
                    value={form.gender}
                    onChange={(e) => setForm({ ...form, gender: e.target.value })}
                    className="w-full px-3 py-2.5 rounded-xl border border-slate-200 bg-slate-50/60 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  >
                    <option value="Male">Male</option>
                    <option value="Female">Female</option>
                    <option value="Unknown">Unknown</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Weight (kg)
                  </label>
                  <input
                    type="number"
                    step="0.1"
                    min="0"
                    value={form.weight}
                    onChange={(e) => setForm({ ...form, weight: Number(e.target.value) })}
                    className="w-full px-3 py-2.5 rounded-xl border border-slate-200 bg-slate-50/60 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Color
                  </label>
                  <input
                    type="text"
                    value={form.color}
                    onChange={(e) => setForm({ ...form, color: e.target.value })}
                    placeholder="White / Golden"
                    className="w-full px-3 py-2.5 rounded-xl border border-slate-200 bg-slate-50/60 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Vaccination Status
                  </label>
                  <select
                    value={form.vaccinationStatus}
                    onChange={(e) => setForm({ ...form, vaccinationStatus: e.target.value })}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/60 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  >
                    <option value="UpToDate">UpToDate</option>
                    <option value="DueSoon">DueSoon</option>
                    <option value="Incomplete">Incomplete</option>
                    <option value="Unknown">Unknown</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Microchip Number
                  </label>
                  <input
                    type="text"
                    value={form.microchipNumber}
                    onChange={(e) => setForm({ ...form, microchipNumber: e.target.value })}
                    placeholder="MC-DOG-001"
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/60 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  />
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-6 pt-1">
                <label className="inline-flex items-center gap-2 text-sm font-semibold text-slate-700 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={form.hasPreExistingCondition}
                    onChange={(e) => setForm({ ...form, hasPreExistingCondition: e.target.checked })}
                    className="w-4 h-4 rounded accent-[#0F4C5C]"
                  />
                  Has Pre-Existing Condition
                </label>

                {editingPet && (
                  <label className="inline-flex items-center gap-2 text-sm font-semibold text-slate-700 cursor-pointer">
                    <input
                      type="checkbox"
                      checked={form.isActive}
                      onChange={(e) => setForm({ ...form, isActive: e.target.checked })}
                      className="w-4 h-4 rounded accent-emerald-600"
                    />
                    Active Pet Profile
                  </label>
                )}
              </div>

              <div className="flex items-center justify-end gap-3 pt-4 border-t border-slate-100">
                <button
                  type="button"
                  onClick={() => setModalOpen(false)}
                  className="px-4 py-2.5 rounded-xl border border-slate-200 text-slate-700 font-bold text-sm hover:bg-slate-50 cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={saving}
                  className="px-5 py-2.5 rounded-xl bg-[#0F4C5C] hover:bg-[#09323D] disabled:opacity-60 text-white font-bold text-sm shadow-md shadow-[#0F4C5C]/25 cursor-pointer"
                >
                  {saving ? 'Saving...' : editingPet ? 'Save Changes' : 'Add Pet'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
