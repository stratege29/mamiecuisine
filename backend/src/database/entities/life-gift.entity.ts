import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  CreateDateColumn,
  ManyToOne,
  JoinColumn,
  Index,
} from 'typeorm';
import { Player } from './player.entity';

@Entity('life_gifts')
@Index(['receiver_id', 'is_claimed'])
@Index(['sender_id', 'receiver_id', 'created_at'])
export class LifeGift {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  sender_id: string;

  @Column({ type: 'uuid' })
  receiver_id: string;

  @Column({ type: 'boolean', default: false })
  is_claimed: boolean;

  @CreateDateColumn()
  created_at: Date;

  @ManyToOne(() => Player)
  @JoinColumn({ name: 'sender_id' })
  sender: Player;

  @ManyToOne(() => Player)
  @JoinColumn({ name: 'receiver_id' })
  receiver: Player;
}
