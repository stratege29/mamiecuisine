import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  UpdateDateColumn,
  OneToOne,
  JoinColumn,
  Index,
} from 'typeorm';
import { Player } from './player.entity';

@Entity('inventories')
@Index(['player_id'], { unique: true })
export class Inventory {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  player_id: string;

  // Power-ups
  @Column({ type: 'int', default: 0 })
  pousse_pousse: number;

  @Column({ type: 'int', default: 0 })
  allume_feu: number;

  @Column({ type: 'int', default: 0 })
  melangeur: number;

  @Column({ type: 'int', default: 0 })
  oeil_de_mamie: number;

  @Column({ type: 'int', default: 0 })
  panier_davance: number;

  @Column({ type: 'int', default: 0 })
  pilon: number;

  @Column({ type: 'int', default: 0 })
  main_de_mamie: number;

  @Column({ type: 'int', default: 0 })
  sablier: number;

  @Column({ type: 'int', default: 0 })
  derniere_chance: number;

  // Legendaries
  @Column({ type: 'int', default: 0 })
  adjovan: number;

  @Column({ type: 'int', default: 0 })
  kankankan: number;

  @Column({ type: 'int', default: 0 })
  sel_du_village: number;

  @UpdateDateColumn()
  updated_at: Date;

  // Relations
  @OneToOne(() => Player)
  @JoinColumn({ name: 'player_id' })
  player: Player;
}
