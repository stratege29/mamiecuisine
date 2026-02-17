import { Injectable, Inject } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository } from 'typeorm';
import Redis from 'ioredis';
import { RemoteConfig } from '@database/entities';
import { REDIS_CLIENT } from '../anticheat/redis.provider';

@Injectable()
export class RemoteConfigService {
  private readonly CACHE_KEY = 'remote_config:all';
  private readonly CACHE_TTL = 300; // 5 minutes

  constructor(
    @InjectRepository(RemoteConfig)
    private readonly remoteConfigRepository: Repository<RemoteConfig>,
    @Inject(REDIS_CLIENT)
    private readonly redis: Redis,
  ) {}

  async getConfig(): Promise<Record<string, any>> {
    // Check Redis cache first
    const cached = await this.redis.get(this.CACHE_KEY);
    if (cached) {
      return JSON.parse(cached);
    }

    // Query all config entries from database
    const configs = await this.remoteConfigRepository.find();

    // Merge into a single object
    const result: Record<string, any> = {};
    for (const config of configs) {
      result[config.config_key] = config.config_value;
    }

    // Cache for 5 minutes
    await this.redis.set(this.CACHE_KEY, JSON.stringify(result), 'EX', this.CACHE_TTL);

    return result;
  }

  async updateConfig(key: string, value: Record<string, any>): Promise<RemoteConfig> {
    let config = await this.remoteConfigRepository.findOne({
      where: { config_key: key },
    });

    if (config) {
      config.config_value = value;
      config.version += 1;
    } else {
      config = this.remoteConfigRepository.create({
        config_key: key,
        config_value: value,
        version: 1,
      });
    }

    await this.remoteConfigRepository.save(config);

    // Invalidate cache
    await this.redis.del(this.CACHE_KEY);

    return config;
  }
}
