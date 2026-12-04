export interface Exercicio {
  id: number;
  muscleGroupId: number;
  name: string;
  description: string;
  active: boolean;
  photo: string | null;
}