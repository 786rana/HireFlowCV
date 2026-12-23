import { Application, Resume } from '../core';

export interface Section { label: string; percent: number }

const SHORTLISTED = ['Shortlisted', 'Interview', 'Hired'];
const SKILLS_FOR_FULL_MARKS = 5;

export function resumeSections(r: Resume): Section[] {
  return [
    { label: 'Contact details', percent: percentOf([r.fullName, r.email, r.phone, r.city]) },
    { label: 'Summary', percent: percentOf([r.summary]) },
    { label: 'Experience', percent: percentOf([r.experiences.some(x => x.description)]) },
    { label: 'Education', percent: percentOf([r.educations.length]) },
    { label: 'Skills', percent: Math.min(100, Math.round(100 * r.skills.length / SKILLS_FOR_FULL_MARKS)) },
  ];
}

export function completeness(r: Resume): number {
  return average(resumeSections(r).map(s => s.percent));
}

export function average(values: number[]): number {
  return values.length ? Math.round(values.reduce((sum, v) => sum + v, 0) / values.length) : 0;
}

export function shortlistRate(applications: Application[]): number {
  return average(applications.map(a => SHORTLISTED.includes(a.status) ? 100 : 0));
}

function percentOf(filled: unknown[]): number {
  return Math.round(100 * filled.filter(Boolean).length / filled.length);
}
